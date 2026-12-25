using System;
using System.Runtime.InteropServices;
using Microsoft.Management.Deployment;
using WinRT;

namespace Community.PowerToys.Run.Plugin.Winget.Winget
{
    /// <summary>
    /// Creates the objects of the winget COM server (App Installer).
    /// The IDs are part of the public winget interface, see
    /// https://github.com/microsoft/winget-cli/blob/master/src/Microsoft.Management.Deployment.Projection/ClassesDefinition.cs.
    /// </summary>
    internal static partial class WingetFactory
    {
        private const uint LocalServer = 0x4;
        private const uint AllowLowerTrustRegistration = 0x4000000;

        public static PackageManager CreatePackageManager()
        {
            return Create<PackageManager>("C53A4F16-787E-42A4-B304-29EFFB4BF597", "B375E3B9-F2E0-5C93-87A7-B67497F7E593");
        }

        public static FindPackagesOptions CreateFindPackagesOptions()
        {
            return Create<FindPackagesOptions>("572DED96-9C60-4526-8F92-EE7D91D38C1A", "A5270EDD-7DA7-57A3-BACE-F2593553561F");
        }

        public static CreateCompositePackageCatalogOptions CreateCompositeOptions()
        {
            return Create<CreateCompositePackageCatalogOptions>("526534B8-7E46-47C8-8416-B1685C327D37", "21ABAA76-089D-51C5-A745-C85EEFE70116");
        }

        public static PackageMatchFilter CreateMatchFilter()
        {
            return Create<PackageMatchFilter>("D02C9DAF-99DC-429C-B503-4E504E4AB000", "D981ECA3-4DE5-5AD7-967A-698C7D60FC3B");
        }

        private static T Create<T>(string clsid, string iid)
        {
            // The second flag is needed when PowerToys runs as administrator.
            uint context = Environment.IsPrivilegedProcess ? LocalServer | AllowLowerTrustRegistration : LocalServer;
            Marshal.ThrowExceptionForHR(CoCreateInstance(new Guid(clsid), 0, context, new Guid(iid), out nint instance));
            try
            {
                return MarshalGeneric<T>.FromAbi(instance);
            }
            finally
            {
                Marshal.Release(instance);
            }
        }

        [LibraryImport("ole32.dll")]
        private static partial int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint instance);
    }
}
