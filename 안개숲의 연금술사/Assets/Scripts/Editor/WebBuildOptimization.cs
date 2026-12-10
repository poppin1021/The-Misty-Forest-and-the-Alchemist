using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// GitHub Pages에서도 별도 서버 헤더 설정 없이 읽을 수 있는 웹빌드와 캐시 구분.
public class WebBuildCacheStamp : IPostprocessBuildWithReport
{
    public int callbackOrder => 1000;
    public void OnPostprocessBuild(BuildReport report)
    {
        if(report.summary.platform!=BuildTarget.WebGL)return;
        Stamp(report.summary.outputPath);
    }
    public static void Stamp(string folder)
    {
        string path=Path.Combine(folder,"index.html");
        if(!File.Exists(path))throw new FileNotFoundException("웹빌드의 index.html을 찾을 수 없습니다.",path);
        string html=File.ReadAllText(path);
        if(html.Contains("// MistyForest build cache stamp"))return;
        string id;using(var sha=SHA256.Create())id=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(html))).Replace("-","").Substring(0,16).ToLowerInvariant();
        const string anchor="var config = {";
        if(!html.Contains(anchor))throw new InvalidOperationException("웹 템플릿의 config 연결을 확인해주세요.");
        html=html.Replace(anchor,"// MistyForest build cache stamp\n      loaderUrl += \"?v="+id+"\";\n      "+anchor);
        File.WriteAllText(path,html,new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(folder,"build-version.json"),"{\"build\":\""+id+"\"}",new UTF8Encoding(false));
    }
}

public static class WebBuildOptimization
{
    [MenuItem("Tools/안개숲/최적화된 웹빌드 내보내기")]
    public static void BuildForPages()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지한 뒤 빌드해주세요.");
        string folder=EditorUtility.OpenFolderPanel("웹빌드 저장 폴더","","");if(string.IsNullOrEmpty(folder))return;
        Build(folder);
    }
    public static void Build(string folder)
    {
        PlayerSettings.WebGL.nameFilesAsHashes=true;
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback=true;
        PlayerSettings.WebGL.debugSymbolMode=WebGLDebugSymbolMode.External;
        PlayerSettings.WebGL.initialMemorySize=128;
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray(),locationPathName=folder,target=BuildTarget.WebGL,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("웹빌드 실패: "+report.summary.result);
        Debug.Log("안개숲 웹빌드 완료: "+folder);
    }
}
