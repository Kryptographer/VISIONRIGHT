using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Visionright
{
    internal static class EmbeddedSdk
    {
        private const string Core = "Microsoft.Web.WebView2.Core";
        private const string Loader = "WebView2Loader.dll";
        private static readonly Assembly App = typeof(EmbeddedSdk).Assembly;
        private static readonly Lazy<Assembly> Managed = new Lazy<Assembly>(
            () => Assembly.Load(Bytes(Core + ".dll")));

        internal static void Register()
        {
            AssemblyName reference = Array.Find(App.GetReferencedAssemblies(), name => name.Name == Core);
            if (reference == null) throw new InvalidDataException("Missing WebView2 SDK reference.");
            AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs args) {
                return args.Name == reference.FullName ? Managed.Value : null;
            };
        }

        private static Stream Resource(string name)
        {
            Stream stream = App.GetManifestResourceStream("Visionright." + name);
            if (stream == null) throw new InvalidDataException("Missing embedded resource: " + name);
            return stream;
        }

        private static byte[] Bytes(string name)
        {
            using (var stream = Resource(name))
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                return buffer.ToArray();
            }
        }

        // Keep the verified file open without write/delete sharing until the SDK has loaded it.
        internal static FileStream OpenLoader(string dataRoot)
        {
            byte[] image = Bytes(Loader);
            using (var sha = SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(image)).Replace("-", "");
                string folder = Path.Combine(dataRoot, "SdkCache", hash);
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, Loader);
                if (!File.Exists(path))
                {
                    string temp = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
                    try
                    {
                        using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                            output.Write(image, 0, image.Length);
                        try { File.Move(temp, path); }
                        catch (IOException) { if (!File.Exists(path)) throw; } // Another instance may have published first.
                    }
                    finally { File.Delete(temp); }
                }
                var input = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                try
                {
                    if (input.Length != image.Length || BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "") != hash)
                        throw new InvalidDataException("The cached WebView2 loader failed verification. Close Visionright, remove its SdkCache folder and retry.");
                    return input;
                }
                catch { input.Dispose(); throw; }
            }
        }

        internal static void PrintLicenses()
        {
            foreach (string name in new[] { "LICENSE", "THIRD-PARTY-NOTICES.md", "DATA-SOURCES.txt",
                "licenses/Microsoft.Web.WebView2/LICENSE.txt", "licenses/Microsoft.Web.WebView2/NOTICE.txt" })
            {
                Console.WriteLine("=== " + name + " ===");
                using (var stream = Resource(name))
                using (var reader = new StreamReader(stream, Encoding.UTF8)) Console.WriteLine(reader.ReadToEnd());
            }
        }
    }
}
