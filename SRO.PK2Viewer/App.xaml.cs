using System;
using System.IO;
using System.Reflection;
using System.Windows;

namespace SRO.PK2Viewer
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Add assembly resolution handler
            AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
            base.OnStartup(e);
        }

        private Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
        {
            try
            {
                // Get the assembly name
                var assemblyName = new AssemblyName(args.Name);
                
                // Check if it's SRO.PK2API
                if (assemblyName.Name == "SRO.PK2API")
                {
                    // Try multiple locations
                    var possiblePaths = new[]
                    {
                        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SRO.PK2API.dll"),
                        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "SRO.PK2API", "bin", "Debug", "net48", "SRO.PK2API.dll"),
                        Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "SRO.PK2API.dll")
                    };
                    
                    foreach (var path in possiblePaths)
                    {
                        if (File.Exists(path))
                        {
                            System.Diagnostics.Debug.WriteLine($"Loading SRO.PK2API from: {path}");
                            return Assembly.LoadFrom(path);
                        }
                    }
                    
                    System.Diagnostics.Debug.WriteLine($"SRO.PK2API not found in any of the expected locations");
                }
            }
            catch (Exception ex)
            {
                // Log the error but don't throw
                System.Diagnostics.Debug.WriteLine($"Assembly resolution failed: {ex.Message}");
            }
            
            return null;
        }
    }
}
