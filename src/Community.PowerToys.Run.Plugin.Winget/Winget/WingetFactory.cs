using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Management.Deployment;
using WinRT;

namespace Community.PowerToys.Run.Plugin.Winget.Winget
{
    /// <summary>
    /// Creates the objects of the official winget interface from the winget engine in the plugin folder.
    /// The engine of App Installer runs in its own process. Talking to that needs a file next to PowerToys.PowerLauncher.exe
    /// (or a packaged app such as Command Palette), which a plugin cannot provide.
    /// </summary>
    internal static class WingetFactory
    {
        private static readonly Lazy<nint> GetFactory = new(Load);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int DllGetActivationFactory(nint className, out nint factory);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ActivateInstance(nint factory, out nint instance);

        public static T Create<T>()
        {
            return Create<T>(GetFactory.Value);
        }

        private static nint Load()
        {
            string folder = Path.GetDirectoryName(typeof(WingetFactory).Assembly.Location);
            nint library = NativeLibrary.Load(Path.Combine(folder, "Microsoft.Management.Deployment.InProc.dll"));
            nint function = NativeLibrary.GetExport(library, nameof(DllGetActivationFactory));

            // winget wants to know who calls, and keeps the downloaded source under this name.
            var settings = Create<PackageManagerSettings>(function);
            settings.SetCallerIdentifier("PowerToysRunPluginWinget");
            settings.SetStateIdentifier("PowerToysRunPluginWinget");
            return function;
        }

        private static T Create<T>(nint function)
        {
            nint factory = 0;
            nint instance = 0;
            nint className = MarshalString.FromManaged(typeof(T).FullName);
            try
            {
                Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<DllGetActivationFactory>(function)(className, out factory));

                // IActivationFactory: three methods of IUnknown, three of IInspectable, then ActivateInstance.
                nint method = Marshal.ReadIntPtr(Marshal.ReadIntPtr(factory), 6 * IntPtr.Size);
                Marshal.ThrowExceptionForHR(Marshal.GetDelegateForFunctionPointer<ActivateInstance>(method)(factory, out instance));
                return MarshalGeneric<T>.FromAbi(instance);
            }
            finally
            {
                MarshalString.DisposeAbi(className);
                Release(factory);
                Release(instance);
            }
        }

        private static void Release(nint pointer)
        {
            if (pointer != 0)
            {
                Marshal.Release(pointer);
            }
        }
    }
}
