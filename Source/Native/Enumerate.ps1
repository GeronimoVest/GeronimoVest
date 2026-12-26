param([string]$Loader = 'D:\SteamLibrary\steamapps\common\GERONIMO\Engine\Binaries\ThirdParty\OpenXR\win64\openxr_loader.dll')
$ErrorActionPreference = 'Stop'
# Test discovery via a process-only path. This does not verify HKCU registration.
$previous = $env:XR_API_LAYER_PATH
$env:XR_API_LAYER_PATH = $PSScriptRoot
try {
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public class CheckLayer {
   [DllImport(@"$Loader",ExactSpelling=true)]
   static extern int xrEnumerateApiLayerProperties(uint cap,out uint n, IntPtr data);
   public static void Run() {
      uint n;
      if(xrEnumerateApiLayerProperties(0,out n,IntPtr.Zero)!=0) throw new Exception("Enumeration failed");
      var p = Marshal.AllocHGlobal((int)n*544);
      try {
        for(int i=0;i<n*544;i++) Marshal.WriteByte(p,i,0);
        for(int i=0;i<n;i++) Marshal.WriteInt32(p,i*544,1);
        if(xrEnumerateApiLayerProperties(n,out n,p)!=0) throw new Exception("Fetch failed");
        for(int i=0;i<n;i++){
          var s=Marshal.PtrToStringAnsi(p+i*544+16);
          Console.WriteLine(s);
          if(s=="XR_APILAYER_LOCAL_geronimo_v140")return;
        }
        throw new Exception("Layer missing");
      }finally{Marshal.FreeHGlobal(p);}
   }
}
"@
[CheckLayer]::Run()
} finally { $env:XR_API_LAYER_PATH = $previous }


