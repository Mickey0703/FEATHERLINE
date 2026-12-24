using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace FeatherLine.Editor {
    // Upgrade only the built player. Never overwrite the Unity installation.
    static class FsrRuntime {
        [PostProcessBuild(1000)]
        public static void Install(BuildTarget target,string output){
            if(target!=BuildTarget.StandaloneWindows64)return;
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Scratch/FSR240"));
            if(!Directory.Exists(dir)){Debug.LogWarning("FSR SDK 2.4 cache absent; using Unity's bundled runtime.");return;}
            var files=new[]{"amd_fidelityfx_loader_dx12.dll","amd_fidelityfx_upscaler_dx12.dll","license.md"};
            var expected=new[]{"E2191D3C0828BE45EB8AFFD4E3EC0378F2293ADC345B772A7170EDCF3B021ECB",
                "AAD4FCCCCB29084A655F9A4F9F613BD22C8C03FB4A0F8840148CC6543B4CCACE",
                "32357259B965D6A8001E9E508BA60EDA6034027C5923A7D226FFBAFF813C2BFB"};
            using(var hash=SHA256.Create())
                for(int i=0;i<files.Length;i++)
                    using(var stream=File.OpenRead(Path.Combine(dir,files[i])))
                        if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","")!=expected[i])
                            throw new UnityEditor.Build.BuildFailedException("Unexpected AMD SDK file: "+files[i]);
            foreach(string file in files)
                File.Copy(Path.Combine(dir,file),Path.Combine(Path.GetDirectoryName(output),
                    file=="license.md"?"AMD-FSR-LICENSE.md":file),true);
            Debug.Log("FSR_RUNTIME installed AMD FSR SDK 2.4.0 / Upscaling 4.1.2");
        }
    }
}
