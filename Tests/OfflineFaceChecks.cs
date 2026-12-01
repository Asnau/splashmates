using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

class OfflineFaceChecks
{
    static int passed;
    static void Check(bool condition, string name) { if (!condition) throw new Exception(name); passed++; }
    static OfflineFaceEvent Valid()
    {
        var value = new OfflineFaceEvent { width=512, height=512, faces=1, landmarks=new float[478*3], blendshapes=new float[52], matrix=new float[16] };
        for(int i=0;i<478;i++){value.landmarks[i*3]=.5f;value.landmarks[i*3+1]=.5f;}
        value.landmarks[33*3]=.3f;value.landmarks[263*3]=.7f;
        value.landmarks[234*3]=.2f;value.landmarks[454*3]=.8f;
        return value;
    }
    static void Main(string[] args)
    {
        if(args.Length==2 && args[0]=="--prepare-gradle")
        {
            OfflineFaceAndroidManifest.Apply(Path.Combine(args[1],"unityLibrary/src/main/AndroidManifest.xml"));
            OfflineFaceAndroidManifest.EnsureUncompressedModel(Path.Combine(args[1],"launcher/build.gradle"));
            Console.WriteLine("Applied actual offline manifest and model packaging rules."); return;
        }
        Check(OfflineFaceMeasurements.Validate(Valid())==null,"Finite single-face measurement");
        Check(OfflineFaceMeasurements.Validate(null)=="InvalidImageSize","Missing result");
        var v=Valid();v.faces=0;Check(OfflineFaceMeasurements.Validate(v)=="NoFace","No face");
        v=Valid();v.faces=2;Check(OfflineFaceMeasurements.Validate(v)=="MultipleFaces","Multiple faces");
        v=Valid();v.landmarks=new float[12];Check(OfflineFaceMeasurements.Validate(v)=="InvalidLandmarks","Truncated model output");
        foreach(float bad in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity,3f})
        {v=Valid();v.landmarks[17]=bad;Check(OfflineFaceMeasurements.Validate(v)=="InvalidLandmarks","Reject invalid coordinate");}
        v=Valid();v.landmarks[30]=-.2f;Check(OfflineFaceMeasurements.Validate(v)=="FaceOutsideImage","Truncated face");
        v=Valid();v.landmarks[33*3]=.69f;Check(OfflineFaceMeasurements.Validate(v)=="FaceTooSmall","Unreliable eye span");
        v=Valid();v.width=2048;Check(OfflineFaceMeasurements.Validate(v)=="InvalidImageSize","Bound native image dimensions");
        v=Valid();v.blendshapes[8]=2;Check(OfflineFaceMeasurements.Validate(v)=="InvalidExpressions","Expression range");
        v=Valid();v.blendshapes=new float[51];Check(OfflineFaceMeasurements.Validate(v)=="InvalidExpressions","Expression shape");
        v=Valid();v.matrix=new float[15];Check(OfflineFaceMeasurements.Validate(v)=="InvalidTransform","Matrix shape");
        v=Valid();v.matrix[0]=float.NaN;Check(OfflineFaceMeasurements.Validate(v)=="InvalidTransform","Matrix finite");
        Check(OfflineFaceMeasurements.Summary(Valid()).Contains("No 3D face"),"Measurement is not reconstruction");
        Check(OfflineFaceMeasurements.FailureDiagnostic(new OfflineFaceEvent{nativePhase="encode-result",nativeError="IllegalStateException"}).Contains("encode-result/IllegalStateException"),"Safe native failure stage and type");
        Check(OfflineFaceMeasurements.FailureDiagnostic(new OfflineFaceEvent{nativePhase="photo/private/path",nativeError="Exception"})=="","Reject unknown diagnostic stages");
        Check(OfflineFaceMeasurements.FailureDiagnostic(new OfflineFaceEvent{nativePhase="detect-full",nativeError="photo/path.jpg"})=="","Reject arbitrary native exception content");
        Check(OfflineFaceMeasurements.FailureDiagnostic(new OfflineFaceEvent{nativePhase="detect-crop",nativeError=new string('x',65)})=="","Bound diagnostic length");
        Check(OfflineFaceMeasurements.FailureDiagnostic(null)=="","Legacy missing diagnostics are safe");
        var gate=new OfflineFaceOperation();int first=gate.Begin();Check(gate.Accepts(first),"Current operation");
        gate.Cancel();Check(!gate.Accepts(first),"Cancelled results rejected");int second=gate.Begin();
        Check(second!=first && !gate.Accepts(first) && gate.Accepts(second),"Late result cannot replace newer photo");
        var other=new OfflineFaceOperation();Check(other.Begin()!=second,"Receiver replacement has unique token");
        string path=Path.Combine(args[0],"OfflineManifestFixture.xml");
        File.WriteAllText(path,"<manifest xmlns:android='http://schemas.android.com/apk/res/android'><uses-permission android:name='android.permission.INTERNET'/><uses-permission android:name='android.permission.VIBRATE'/><application android:allowBackup='true'><activity android:name='ExistingUnityActivity'/></application></manifest>");
        OfflineFaceAndroidManifest.Apply(path);OfflineFaceAndroidManifest.Apply(path);
        var doc=XDocument.Load(path);XNamespace android="http://schemas.android.com/apk/res/android", tools="http://schemas.android.com/tools";
        Check(doc.Root.Elements("uses-permission").Count(e=>(string)e.Attribute(android+"name")=="android.permission.INTERNET")==1,"Idempotent network removal marker");
        Check(doc.Root.Elements("uses-permission").Single(e=>(string)e.Attribute(android+"name")=="android.permission.INTERNET").Attribute(tools+"node").Value=="remove","Network blocked across dependency merge");
        Check(doc.Root.Element("application").Element("activity").Attribute(android+"name").Value=="ExistingUnityActivity","Preserve existing activity");
        Check(doc.Root.Elements("uses-permission").Any(e=>(string)e.Attribute(android+"name")=="android.permission.VIBRATE"),"Preserve haptics");
        Check((string)doc.Root.Element("application").Attribute(android+"allowBackup")=="false","Private data excluded from backup");
        File.WriteAllText(Path.Combine(args[0],"OfflineFaceChecks.json"),"{\"passed\":"+passed+",\"scope\":\"Pure measurement/operation and generated manifest tests; no inference or device result\"}");
        Console.WriteLine("Offline face checks passed: "+passed);
    }
}
