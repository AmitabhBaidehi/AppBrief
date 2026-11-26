using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using AppBrief.Contracts.Configuration;
using AppBrief.Contracts.Security;

namespace AppBrief.Security.Credentials;

/// <summary>Persists secrets using Windows DPAPI with user scope and a random installation entropy key.</summary>
public sealed class DpapiSecureSecretStore : ISecureSecretStore
{
    private const uint CryptProtectUiForbidden = 0x1;
    private readonly string _rootDirectory;
    private readonly string _installationKeyPath;
    private readonly string _credentialsDirectory;

    /// <summary>Creates a store below the current user's local application data folder.</summary>
    /// <param name="identity">Product identity used for the application data folder.</param>
    /// <param name="directory">Optional directory override for isolated tests.</param>
    public DpapiSecureSecretStore(IProductIdentity identity, string? directory = null)
    {
        ArgumentNullException.ThrowIfNull(identity);
        _rootDirectory = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            identity.Name,
            "secrets");
        _installationKeyPath = Path.Combine(_rootDirectory, "installation-key.bin");
        _credentialsDirectory = Path.Combine(_rootDirectory, "credentials");
    }

    /// <inheritdoc />
    public void Save(string key, string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(secret);
        EnsureWindows();

        var plainBytes = Encoding.UTF8.GetBytes(secret);
        var installationKey = LoadOrCreateInstallationKey();
        try
        {
            var encrypted = Protect(plainBytes, installationKey);
            try
            {
                WriteAtomically(GetCredentialPath(key), encrypted);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encrypted);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
            CryptographicOperations.ZeroMemory(installationKey);
        }
    }

    /// <inheritdoc />
    public bool TryGet(string key, out string? secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        EnsureWindows();

        var path = GetCredentialPath(key);
        if (!File.Exists(path))
        {
            secret = null;
            return false;
        }

        var encrypted = File.ReadAllBytes(path);
        var installationKey = LoadOrCreateInstallationKey();
        try
        {
            var plainBytes = Unprotect(encrypted, installationKey);
            try
            {
                secret = new UTF8Encoding(false, true).GetString(plainBytes);
                return true;
            }
            catch (DecoderFallbackException exception)
            {
                throw new InvalidDataException("The saved credential could not be decoded. Remove it and enter it again.", exception);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plainBytes);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encrypted);
            CryptographicOperations.ZeroMemory(installationKey);
        }
    }

    /// <inheritdoc />
    public void Remove(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        EnsureWindows();
        var path = GetCredentialPath(key);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private byte[] LoadOrCreateInstallationKey()
    {
        if (File.Exists(_installationKeyPath))
        {
            var protectedKey = File.ReadAllBytes(_installationKeyPath);
            try
            {
                return Unprotect(protectedKey, Array.Empty<byte>());
            }
            finally
            {
                CryptographicOperations.ZeroMemory(protectedKey);
            }
        }

        Directory.CreateDirectory(_rootDirectory);
        var installationKey = RandomNumberGenerator.GetBytes(32);
        var protectedBytes = Protect(installationKey, Array.Empty<byte>());
        try
        {
            WriteInstallationKeyOnce(_installationKeyPath, protectedBytes);
            return installationKey;
        }
        catch (IOException) when (File.Exists(_installationKeyPath))
        {
            CryptographicOperations.ZeroMemory(installationKey);
            return LoadOrCreateInstallationKey();
        }
        catch
        {
            CryptographicOperations.ZeroMemory(installationKey);
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(protectedBytes);
        }
    }

    private string GetCredentialPath(string key)
    {
        var keyBytes = Encoding.UTF8.GetBytes(key);
        var hash = SHA256.HashData(keyBytes);
        CryptographicOperations.ZeroMemory(keyBytes);
        var fileName = Convert.ToHexString(hash).ToUpperInvariant() + ".bin";
        CryptographicOperations.ZeroMemory(hash);
        return Path.Combine(_credentialsDirectory, fileName);
    }

    private static byte[] Protect(byte[] value, byte[] entropy)
    {
        var input = ToBlob(value);
        var entropyBlob = ToBlob(entropy);
        DataBlob output = default;
        try
        {
            if (!CryptProtectData(ref input, null, ref entropyBlob, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out output))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not encrypt the credential.");
            }

            return FromBlob(output);
        }
        finally
        {
            ClearAndFree(input);
            ClearAndFree(entropyBlob);
            if (output.Data != IntPtr.Zero)
            {
                LocalFree(output.Data);
            }
        }
    }

    private static byte[] Unprotect(byte[] value, byte[] entropy)
    {
        var input = ToBlob(value);
        var entropyBlob = ToBlob(entropy);
        DataBlob output = default;
        try
        {
            if (!CryptUnprotectData(ref input, IntPtr.Zero, ref entropyBlob, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out output))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not decrypt the saved credential.");
            }

            return FromBlob(output);
        }
        finally
        {
            ClearAndFree(input);
            ClearAndFree(entropyBlob);
            if (output.Data != IntPtr.Zero)
            {
                Marshal.Copy(new byte[output.Length], 0, output.Data, output.Length);
                LocalFree(output.Data);
            }
        }
    }

    private static DataBlob ToBlob(byte[] value)
    {
        if (value.Length == 0)
        {
            return default;
        }

        var data = Marshal.AllocHGlobal(value.Length);
        Marshal.Copy(value, 0, data, value.Length);
        return new DataBlob { Length = value.Length, Data = data };
    }

    private static byte[] FromBlob(DataBlob blob)
    {
        var bytes = new byte[blob.Length];
        if (blob.Length > 0)
        {
            Marshal.Copy(blob.Data, bytes, 0, blob.Length);
        }

        return bytes;
    }

    private static void ClearAndFree(DataBlob blob)
    {
        if (blob.Data == IntPtr.Zero)
        {
            return;
        }

        Marshal.Copy(new byte[blob.Length], 0, blob.Data, blob.Length);
        Marshal.FreeHGlobal(blob.Data);
    }

    private static void WriteAtomically(string path, byte[] contents)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidOperationException("The secret store path has no directory.");
        Directory.CreateDirectory(directory);
        var temporaryPath = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllBytes(temporaryPath, contents);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void WriteInstallationKeyOnce(string path, byte[] contents)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidOperationException("The secret store path has no directory.");
        Directory.CreateDirectory(directory);
        var temporaryPath = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllBytes(temporaryPath, contents);
            File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void EnsureWindows()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Credential storage requires Windows user-scoped DPAPI.");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int Length;
        public IntPtr Data;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptProtectData(
        ref DataBlob dataIn,
        string? description,
        ref DataBlob optionalEntropy,
        IntPtr reserved,
        IntPtr prompt,
        uint flags,
        out DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptUnprotectData(
        ref DataBlob dataIn,
        IntPtr description,
        ref DataBlob optionalEntropy,
        IntPtr reserved,
        IntPtr prompt,
        uint flags,
        out DataBlob dataOut);

    [DllImport("kernel32.dll", EntryPoint = "LocalFree")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr LocalFree(IntPtr memory);
}
