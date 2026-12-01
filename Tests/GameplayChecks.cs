using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using UnityEngine;

// Compiles with the actual production helper sources; no Unity player is faked.
class GameplayChecks
{
    static int assertions;
    static void Assert(bool condition, string name)
    { assertions++; if (!condition) throw new Exception(name); }

    static void Rounds()
    {
        var c = new GameRoundClock();
        Assert(!c.IsPlaying(0) && !c.TryPause(0) && !c.TryResume(0), "Ready gates");
        Assert(c.TryStart(10,45) && !c.TryStart(11,45), "Start once");
        int first = c.RoundId;
        Assert(c.TryPause(20) && c.Remaining(1000) == 35, "Pause freezes budget");
        Assert(c.IsRoundCurrent(first) && !c.AcceptsRound(first,1000), "Paused projectile retained, award rejected");
        Assert(!c.TryStart(1000,45) && !c.TryPause(1000) && !c.FinishIfExpired(1000), "Paused state gates");
        Assert(c.TryResume(1000) && c.RoundId == first, "Resume identity");
        Assert(c.AcceptsRound(first,1034.999) && !c.AcceptsRound(first,1035), "Exact deadline");
        Assert(!c.TryPause(1035) && c.FinishIfExpired(1035), "Expired cannot pause");
        Assert(!c.IsRoundCurrent(first) && !c.TryResume(1035), "Results gates");
        for (int i = 0; i < 100; i++)
        {
            double now = 2000 + i * 100;
            int old = c.RoundId;
            Assert(c.TryStart(now,45) && !c.AcceptsRound(old,now), "Retry isolation");
            Assert(c.Remaining(now)==45 && c.TryPause(now+5), "Retry pause");
            Assert(c.Remaining(now+80)==40 && c.TryResume(now+80), "No pause time consumption");
            Assert(!c.FinishIfExpired(now+119.99) && c.FinishIfExpired(now+120), "Resumed deadline");
        }
        Assert(c.TryStart(99999,0) && c.Remaining(99999)==1, "Minimum duration");
        Console.WriteLine("PASS round state, 100 retries, pause and deadline isolation");
    }

    static void Combos()
    {
        var c = new ComboTracker(); int total = 0;
        int[] multipliers = {1,1,1,2,2,2,3,3};
        for (int i=0;i<multipliers.Length;i++)
        {
            int m=c.RegisterHit(i*.5,3,3,3);
            Assert(m==multipliers[i] && c.Streak==i+1,"Combo tiers"); total+=10*m;
        }
        Assert(total==150,"Combo awarded totals");
        Assert(!c.Expire(6.499,3) && c.Expire(6.5,3),"Combo timeout boundary");
        Assert(c.Streak==0 && c.Multiplier==1 && !c.Reset(),"Idempotent combo reset");
        c.RegisterHit(10,3,3,3); c.RegisterHit(13,3,3,3);
        Assert(c.Streak==1,"Timeout checked even without Update");
        c.Reset();
        for(int i=0;i<20;i++) Assert(c.RegisterHit(i*.1f,3,1,1)==1,"Flat scoring option");
        Console.WriteLine("PASS combos, caps, miss/timeout resets and score totals");
    }

    static void Touches()
    {
        var gate=new TouchGestureGate();
        Assert(gate.TryBegin(1,true),"First touch begins");
        Assert(!gate.TryBegin(2,true) && !gate.TryBegin(1,true),"Additional/held fingers suppressed");
        Assert(!gate.TryBegin(0,false) && gate.TryBegin(1,true),"Release permits new gesture");
        gate.Reset();
        Assert(!gate.TryBegin(1,false) && !gate.TryBegin(2,true),"Resumed held contact does not throw");
        gate.Reset(); Assert(gate.TryBegin(1,true),"Fresh gesture after background reset");
        Console.WriteLine("PASS one-attempt touch gesture and multitouch policy");
    }

    static void Aim()
    {
        var random = new System.Random(112);
        Vector3 gravity=new Vector3(0,-9.81f,0);
        for(int i=0;i<500;i++)
        {
            Vector3 target = new Vector3((float)(random.NextDouble()*30-15),
                (float)(random.NextDouble()*15-5),(float)(random.NextDouble()*29+.01));
            float speed=(float)(random.NextDouble()*65+5);
            bool found=ProjectileAim.TryGetLaunchDirection(target,speed,gravity,out Vector3 direction,out float t);
            if(!found) continue;
            Vector3 reached=direction*speed*t+gravity*(.5f*t*t);
            Assert(t>0 && !float.IsNaN(t) && Math.Abs(direction.magnitude-1)<.00001,"Finite normalized aim");
            Assert((reached-target).magnitude<.01f,"Ballistic target reconstruction");
        }
        Assert(!ProjectileAim.TryGetLaunchDirection(new Vector3(0,0,20),1,gravity,out _,out _),"Unreachable fallback");
        Assert(!ProjectileAim.TryGetLaunchDirection(Vector3.zero,60,gravity,out _,out _),"Degenerate aim fallback");
        Assert(ProjectileAim.TryGetLaunchDirection(new Vector3(0,2,0),60,gravity,out _,out _),"Vertical aim");
        Assert(ProjectileAim.TryGetLaunchDirection(new Vector3(1,2,3),60,Vector3.zero,out _,out _),"Zero-gravity aim");
        Console.WriteLine("PASS 500 deterministic aim cases and solver edge conditions");
    }

    static void Manifest(string output)
    {
        string path=Path.Combine(output,"ManifestFixture.xml");
        const string xml="<manifest xmlns:android='http://schemas.android.com/apk/res/android' package='test.game'>"+
            "<uses-permission android:name='android.permission.INTERNET'/><application android:label='Game'>"+
            "<activity android:name='com.unity3d.player.UnityPlayerGameActivity' android:exported='true'/></application></manifest>";
        File.WriteAllText(path,xml); XNamespace android="http://schemas.android.com/apk/res/android";
        XElement app=new XElement(XDocument.Load(path).Root.Element("application"));
        Assert(AndroidHapticsManifest.EnsurePermission(path),"Permission added");
        XDocument changed=XDocument.Load(path);
        Assert(changed.Root.Elements("uses-permission").Count(x=>(string)x.Attribute(android+"name")=="android.permission.VIBRATE")==1,"Single vibration permission");
        Assert(XNode.DeepEquals(app,changed.Root.Element("application")),"Existing application preserved");
        string once=File.ReadAllText(path);
        Assert(!AndroidHapticsManifest.EnsurePermission(path) && File.ReadAllText(path)==once,"Idempotent manifest");
        File.WriteAllText(path,"<invalid/>"); bool rejected=false;
        try { AndroidHapticsManifest.EnsurePermission(path); } catch(InvalidDataException) { rejected=true; }
        Assert(rejected && File.ReadAllText(path)=="<invalid/>","Invalid manifest preserved/rejected");
        Console.WriteLine("PASS manifest merging and activity preservation");
    }

    static void Layout(string output)
    {
        Type view=Assembly.LoadFrom(Path.Combine(output,"Runtime.UNITY_EDITOR.dll")).GetType("RoundUI");
        MethodInfo fit=view.GetMethod("CalculateMenuScale",BindingFlags.NonPublic|BindingFlags.Static);
        MethodInfo clamp=view.GetMethod("ClampPopupPosition",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(Vector2 size in new[]{new Vector2(1080,1920),new Vector2(1920,1080),new Vector2(800,600),new Vector2(640,400)})
        {
            float scale=(float)fit.Invoke(null,new object[]{size});
            Assert(scale>0 && scale<=1 && 840*scale<=size.x-32+.001 && 960*scale<=size.y-32+.001,"Menu safe-area fit");
            Rect bounds=new Rect(-size.x*.5f,-size.y*.5f,size.x,size.y);
            foreach(Vector2 point in new[]{new Vector2(-5000,-5000),Vector2.zero,new Vector2(5000,5000)})
            {
                Vector2 p=(Vector2)clamp.Invoke(null,new object[]{point,bounds,55f});
                Assert(p.x-150>=bounds.xMin-.001 && p.x+150<=bounds.xMax+.001,"Popup horizontal margins");
                Assert(p.y-40>=bounds.yMin-.001 && p.y+40+55<=bounds.yMax-128+.001,"Popup HUD/rise margins");
            }
        }
        Console.WriteLine("PASS actual compiled menu and popup sizing methods");
    }

    static void Audio(string root)
    {
        foreach(string name in new[]{"TomatoThrow","TomatoImpact","TomatoPhotoHit"})
        using(var reader=new BinaryReader(File.OpenRead(Path.Combine(root,"Assets","_Project","Audio",name+".wav"))))
        {
            Assert(new string(reader.ReadChars(4))=="RIFF","WAV RIFF"); reader.ReadInt32();
            Assert(new string(reader.ReadChars(8))=="WAVEfmt ","WAV format");
            Assert(reader.ReadInt32()==16 && reader.ReadInt16()==1 && reader.ReadInt16()==1,"Mono PCM");
            Assert(reader.ReadInt32()==22050,"Sample rate"); reader.ReadInt32();reader.ReadInt16();
            Assert(reader.ReadInt16()==16,"16-bit samples"); reader.ReadChars(4); int bytes=reader.ReadInt32();
            double energy=0,peak=0;
            for(int i=0;i<bytes/2;i++){double sample=reader.ReadInt16()/32767.0;energy+=sample*sample;peak=Math.Max(peak,Math.Abs(sample));}
            Assert(peak<=.35001 && energy>0 && peak*4*.7<1,"Non-silent bounded audio with mix headroom");
        }
        Console.WriteLine("PASS all three audio assets and supplied mix headroom");
    }

    static void MovingTargetPolicy()
    {
        var motion = new HorizontalTargetMotion();
        motion.Reset(1, 0, -3, 3);
        Assert(motion.Direction == 1 && motion.Position == 0, "Movement starts centered and rightward");
        for (int i = 0; i < 20000; i++)
        {
            float previous = motion.Position;
            float x = motion.Tick(1, true, true, .02f, 1.5f, -3, 3, 0);
            Assert(x >= -3 && x <= 3, "Repeated endpoint reversals stay inside bounds");
            Assert(Math.Abs(x - previous) <= .03001f, "Traversal has no teleport at reversals");
        }
        float held = motion.Position; int direction = motion.Direction;
        foreach (bool enabled in new[] { true, false })
        {
            Assert(motion.Tick(1, false, enabled, 100, 3, -3, 3, 0) == held,
                "Ready, pause and results do not consume movement");
            Assert(motion.Direction == direction, "Pause preserves direction");
        }
        Assert(motion.Tick(1, true, false, 100, 3, -3, 3, 0) == held, "Stationary fallback");
        Assert(motion.Tick(1, true, true, 0, 3, -3, 3, 0) == held, "Zero timestep holds");
        Assert(motion.Tick(1, true, true, .02f, 0, -3, 3, 0) == held, "Zero speed holds");
        for (int round = 2; round <= 101; round++)
        {
            Assert(motion.Tick(round, false, true, .02f, 1.5f, -3, 3, 0) == 0 &&
                motion.Direction == 1 && motion.RoundId == round, "Retry resets phase and direction");
            for (int i = 0; i < 37; i++) motion.Tick(round, true, true, .02f, 1.5f, -3, 3, 0);
        }
        motion.Reset(102, 0, -3, 3);
        motion.Tick(102, true, true, 2, 1.5f, -3, 3, 0);
        Assert(Math.Abs(motion.Position - 3) < .00001 && motion.Direction == -1, "Exact right endpoint reverses");
        motion.Tick(102, true, true, 4, 1.5f, -3, 3, 0);
        Assert(Math.Abs(motion.Position + 3) < .00001 && motion.Direction == 1, "Exact left endpoint reverses");
        var partitioned = new HorizontalTargetMotion(); partitioned.Reset(103, 0, -1.2f, .8f);
        motion.Reset(103, 0, -1.2f, .8f);
        motion.Tick(103, true, true, 1000, 3, -1.2f, .8f, 0);
        for (int i = 0; i < 10000; i++) partitioned.Tick(103, true, true, .1f, 3, -1.2f, .8f, 0);
        Assert(Math.Abs(partitioned.Position - motion.Position) < .01, "Large steps preserve reflected travel distance");
        motion.Reset(104, 3, -.5f, .5f);
        Assert(motion.Position == .5f, "Start is clamped to safe range");
        Assert(motion.Tick(104, true, true, .02f, 1.5f, .1f, .1f, 0) == .1f, "Collapsed bounds stop movement");
        Console.WriteLine("PASS movement bounds, reversals, 100 retries, pause/results and stationary fallback");
    }

    static void AttachmentGeometry()
    {
        for (int i = 0; i < 500; i++)
        {
            double angle = i * .017;
            Quaternion physicsRotation = new Quaternion(0, (float)Math.Sin(angle / 2), 0, (float)Math.Cos(angle / 2));
            Quaternion renderRotation = new Quaternion(0, (float)Math.Sin((angle + .03) / 2), 0, (float)Math.Cos((angle + .03) / 2));
            Vector3 physicsPosition = new Vector3(i * .01f - 3, 1.7f, 7);
            Vector3 renderPosition = physicsPosition + new Vector3(-.025f, 0, 0);
            Vector3 local = new Vector3(.75f, .9f, -.003f);
            Vector3 contact = physicsPosition + physicsRotation * local;
            Vector3 rendered = SplatterAttachmentPose.ToVisualPoint(contact, physicsPosition, physicsRotation, renderPosition, renderRotation);
            Assert((rendered - (renderPosition + renderRotation * local)).magnitude < .00002f,
                "Physics impact maps to the same anchor-local point in the interpolated render pose");
            Vector3 normal = physicsRotation * new Vector3(0, 0, -1);
            Vector3 renderedNormal = SplatterAttachmentPose.ToVisualDirection(normal, physicsRotation, renderRotation);
            Assert((renderedNormal - renderRotation * new Vector3(0, 0, -1)).magnitude < .00002f,
                "Contact normal follows render pose without changing clipping orientation");
            foreach (Vector3 corner in new[] { new Vector3(-.02f, -.02f, 0), new Vector3(.02f, .02f, 0) })
            {
                Vector3 vertex = contact + physicsRotation * corner;
                Vector3 attached = SplatterAttachmentPose.ToVisualPoint(vertex, physicsPosition, physicsRotation, renderPosition, renderRotation);
                Assert((attached - (renderPosition + renderRotation * (local + corner))).magnitude < .00002f,
                    "The complete clipped stamp follows rigidly without shape distortion");
            }
            Vector3 stationary = SplatterAttachmentPose.ToVisualPoint(contact, physicsPosition, physicsRotation, physicsPosition, physicsRotation);
            Assert((stationary - contact).magnitude < .00002f, "Identical poses preserve static placement");
        }
        Console.WriteLine("PASS impact/render pose attachment and rigid stamp geometry (not native Transform/interpolation)");
    }

    static void MovingTargetScene(string root)
    {
        string scene = File.ReadAllText(Path.Combine(root, "Assets/_Project/Scenes/GameScene.unity"));
        var blocks = Regex.Matches(scene, @"(?ms)^--- !u!\d+ &(-?\d+)[^\r\n]*\r?\n(.*?)(?=^--- !u!|\z)")
            .Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        Assert(blocks.Count == Regex.Matches(scene, @"(?m)^--- !u!").Count, "Unique scene object IDs");
        foreach (string block in blocks.Values)
            foreach (Match reference in Regex.Matches(block, @"\{fileID: (-?\d+)\}"))
                Assert(reference.Groups[1].Value == "0" || blocks.ContainsKey(reference.Groups[1].Value), "Scene local reference resolves");
        Assert(blocks["1464573638"].Contains("1464573640") && blocks["1464573638"].Contains("1464573641"),
            "Rigidbody and mover are on the visible root PhotoStand");
        string body = blocks["1464573640"];
        Assert(body.Contains("m_IsKinematic: 1") && body.Contains("m_UseGravity: 0") && body.Contains("m_Interpolate: 1"),
            "Saved target is kinematic, gravity-free and interpolated");
        string mover = blocks["1464573641"];
        Assert(mover.Contains("session: {fileID: 533769108}") && mover.Contains("playerCamera: {fileID: 253802034}") &&
            mover.Contains("leftWall: {fileID: 2038542150}") && mover.Contains("rightWall: {fileID: 2141346008}"),
            "Mover references session, original camera and room boundaries");
        Assert(blocks["614315256"].Contains("m_Enabled: 1") && blocks["614315259"].Contains("m_Enabled: 0"),
            "Verified original photo collider remains enabled; duplicate retained disabled after native equivalence tests");
        Assert(blocks["614315261"].Contains("pointsPerHit: 10") && blocks["614315261"].Contains("scoreManager: {fileID: 533769107}"),
            "Photo scoring reference and value retained");
        Assert(blocks["614315260"].Contains("localSize: {x: 1, y: 1}"), "Photo clipping bounds retained");
        Console.WriteLine("PASS saved scene moving-target configuration, local references and retained photo colliders/scoring");
    }

    static void ArcadeMovement()
    {
        var tuning = new TargetMovementTuning();
        Assert(ArcadeTargetMotion.Stage(14.999f, tuning) == 0 && ArcadeTargetMotion.Stage(15, tuning) == 1 &&
            ArcadeTargetMotion.Stage(30, tuning) == 2, "Difficulty thresholds");
        int tells = 0, dodges = 0;
        for (int round = 1; round <= 120; round++)
        {
            var a = new ArcadeTargetMotion(); var b = new ArcadeTargetMotion();
            a.Reset(round, 0, -3, 3, tuning); b.Reset(round, 0, -3, 3, tuning);
            float tellStart = -1, lastDodgeEnd = -100;
            for (int tick = 0; tick < 2250; tick++)
            {
                float elapsed = tick * .02f, previous = a.Position;
                TargetMovementState old = a.State;
                // Repeatable hits can slow traversal but never interrupt an already announced dodge.
                if (tick % 41 == 0) { a.ReactToHit(tuning); b.ReactToHit(tuning); }
                float held = b.Position, active = b.ActiveSeconds; TargetMovementState heldState = b.State;
                b.Tick(round, false, true, 30, 1.5f, -3, 3, 0, elapsed + 30, tuning);
                Assert(b.Position == held && b.ActiveSeconds == active && b.State == heldState, "Pause/results freeze state, phase and RNG schedule");
                a.Tick(round, true, true, .02f, 1.5f, -3, 3, 0, elapsed, tuning);
                b.Tick(round, true, true, .02f, 1.5f, -3, 3, 0, elapsed, tuning);
                Assert(a.Position >= -3 && a.Position <= 3, "Arcade target stays in arena");
                Assert(Math.Abs(a.Position - previous) <= .0601f, "Traverse and dodge stay below 3 m/s; no teleports");
                Assert(a.Position == b.Position && a.State == b.State && a.DodgeDirection == b.DodgeDirection,
                    "Paused run matches uninterrupted deterministic run");
                if (a.State == TargetMovementState.TelegraphDodge && old != a.State)
                {
                    tells++; tellStart = a.ActiveSeconds;
                    Assert(elapsed >= 3.99f && a.ActiveSeconds - lastDodgeEnd >= 3f, "No early dodge or cooldown violation");
                }
                if (a.State == TargetMovementState.Dodge && old != a.State)
                {
                    dodges++;
                    Assert(old == TargetMovementState.TelegraphDodge && a.ActiveSeconds - tellStart >= .199f,
                        "Every dodge has at least a 0.2-second tell");
                    Assert(!a.ReactToHit(tuning) && !b.ReactToHit(tuning), "Hits cannot cancel or change a committed dodge");
                }
                if (old == TargetMovementState.Dodge && a.State == TargetMovementState.Recover) lastDodgeEnd = a.ActiveSeconds;
            }
            a.Reset(round, 0, -3, 3, tuning);
            Assert(a.Position == 0 && a.State == TargetMovementState.Traverse && a.ActiveSeconds == 0 && a.Difficulty == 0,
                "Retry clears dodge, tell, recovery, reaction and difficulty phase");
        }
        Assert(tells > 300 && dodges > 300, "Many scheduled dodges exercised across 120 complete rounds");
        var narrow = new ArcadeTargetMotion(); narrow.Reset(1, 0, -.05f, .05f, tuning);
        for (int i = 0; i < 5000; i++)
        {
            narrow.Tick(1, true, true, .02f, 100, -.05f, .05f, 0, i * .02f, tuning);
            Assert(narrow.Position >= -.05f && narrow.Position <= .05f && narrow.State != TargetMovementState.Dodge,
                "Narrow arena skips unreadable sidesteps and keeps bounded traversal");
        }
        Assert(TargetModeRules.CanSwitch(GameRoundState.Ready) && TargetModeRules.CanSwitch(GameRoundState.Results) &&
            !TargetModeRules.CanSwitch(GameRoundState.Playing) && !TargetModeRules.CanSwitch(GameRoundState.Paused), "Mode switching cannot affect in-flight/paused rounds");
        Assert(TargetModeRules.Next(TargetMode.StaticPhoto, false) == TargetMode.MovingPhoto &&
            TargetModeRules.Next(TargetMode.StaticPhoto, true) == TargetMode.Avatar, "Missing avatar preserves working photo fallback");
        for (int mask = 0; mask < 32; mask++) Assert(TargetModeRules.CanUseAvatar((mask&1)!=0, (mask&2)!=0, (mask&4)!=0,
            (mask&8)!=0, (mask&16)!=0) == (mask == 31), "Avatar readiness requires rig/controller/rights/provenance");
        Console.WriteLine("PASS 120 full arcade rounds, readable scheduled dodges, speed/bounds, pause determinism, reset and avatar mode gates");
    }

    static void LicensedAssets(string root)
    {
        string folder = Path.Combine(root, "Assets/ThirdParty/Rocketbox");
        string manifest = File.ReadAllText(Path.Combine(folder, "SOURCE_MANIFEST.json"));
        Assert(manifest.Contains("0943055db6ec570bcef9f2c8b41c9e5467c808f9") && manifest.Contains("MIT"), "Pinned source and asset license recorded");
        int checkedFiles = 0;
        foreach (Match match in Regex.Matches(manifest, "\"localPath\"\\s*:\\s*\"([^\"]+)\",\\s*\"bytes\"\\s*:\\s*(\\d+),\\s*\"sha256\"\\s*:\\s*\"([^\"]+)\""))
        {
            string path = Path.Combine(root, match.Groups[1].Value);
            Assert(new FileInfo(path).Length == long.Parse(match.Groups[2].Value), "Downloaded asset size matches manifest");
            using (SHA256 hash = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                Assert(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "") == match.Groups[3].Value, "Downloaded asset digest matches manifest");
            checkedFiles++;
        }
        Assert(checkedFiles == 7, "All seven licensed source files checked");
        string license = File.ReadAllText(Path.Combine(folder, "LICENSE.md"));
        Assert(license.Contains("MIT License") && license.Contains("Copyright (c) 2020 Microsoft"), "Original license notice retained");
        Assert(license == File.ReadAllText(Path.Combine(root, "Assets/StreamingAssets/ThirdParty/Rocketbox-LICENSE.txt")),
            "License is also bundled in player StreamingAssets");
        Console.WriteLine("PASS downloaded model/texture/clip digests, pinned provenance and bundled license notice");
    }

    static void PreparedAvatar(string root)
    {
        string assets = Path.Combine(root, "Assets");
        var map = Directory.GetFiles(assets, "*.meta", SearchOption.AllDirectories)
            .Select(path => new { path, guid = Regex.Match(File.ReadAllText(path), @"(?m)^guid: (\w+)").Groups[1].Value })
            .Where(item => item.guid.Length == 32).ToDictionary(item => item.guid, item => item.path.Substring(0, item.path.Length - 5));
        string definition = File.ReadAllText(Path.Combine(assets, "_Project/Avatars/GenericAvatarDefinition.asset"));
        Match prefabRef = Regex.Match(definition, @"targetPrefab: \{fileID: (-?\d+), guid: (\w+)");
        Assert(prefabRef.Success && map.ContainsKey(prefabRef.Groups[2].Value), "Prepared definition resolves to the actual avatar prefab");
        string prefab = File.ReadAllText(map[prefabRef.Groups[2].Value]);
        Assert(Regex.IsMatch(prefab, @"(?s)^.*?GameObject:.*?m_Name: AvatarTarget.*?m_IsActive: 0"),
            "Prepared root is inactive for reference injection before Awake");
        string regionGuid = Regex.Match(File.ReadAllText(Path.Combine(assets, "Scripts/AvatarHitRegion.cs.meta")), @"guid: (\w+)").Groups[1].Value;
        Assert(Regex.Matches(prefab, "guid: " + regionGuid).Count == 3, "Prepared avatar has three explicit hit-region components");
        foreach (string field in new[] { "leftUpperLeg", "leftLowerLeg", "leftFoot", "rightUpperLeg", "rightLowerLeg", "rightFoot",
            "headCollider", "bodyCollider", "legsCollider" })
        {
            Match reference = Regex.Match(prefab, @"(?m)^  " + field + @": \{fileID: (-?\d+)\}");
            Assert(reference.Success && reference.Groups[1].Value != "0" && prefab.Contains("&" + reference.Groups[1].Value),
                "Prepared crouch bone/proxy reference resolves locally: " + field);
        }
        foreach (string path in Directory.GetFiles(Path.Combine(assets, "_Project/Avatars/Prepared"), "*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".prefab") || path.EndsWith(".anim") || path.EndsWith(".controller")))
        {
            foreach (Match guid in Regex.Matches(File.ReadAllText(path), @"guid: ([a-f0-9]{32})"))
                Assert(guid.Groups[1].Value.StartsWith("0000000000000000") || map.ContainsKey(guid.Groups[1].Value),
                    "Copied prepared asset reference resolves in the working project");
        }
        Assert(File.ReadAllText(Path.Combine(assets, "_Project/Scenes/GameScene.unity")).Contains("targetModes: {fileID: 533769113}"),
            "Target mode UI is wired in the saved scene");
        Console.WriteLine("PASS copied avatar prefab, controller/clip GUID graph, explicit hit regions and scene mode UI wiring");
    }

    static void ArenaPaths()
    {
        Vector2 minimum=new Vector2(-2.5f,6),maximum=new Vector2(2.5f,10.5f);
        foreach(ArenaMovementPattern pattern in Enum.GetValues(typeof(ArenaMovementPattern)))
        for(int round=0;round<25;round++)
        {
            var tuning=new ArenaMovementTuning{pattern=pattern};
            var a=new ArenaTargetMotion();var b=new ArenaTargetMotion();
            var start=new Vector2(0,7);a.Reset(round,1337,start);b.Reset(round,1337,start);
            float minDepth=7,maxDepth=7;
            for(int frame=0;frame<2250;frame++)
            {
                int difficulty=frame>=1500?2:frame>=750?1:0;float speed=1.5f*(difficulty==2?1.7f:difficulty==1?1.35f:1);
                Vector2 before=a.Position;
                Vector2 p=a.Tick(true,.02f,speed,minimum,maximum,(frame/150)%2==0?1:-1,difficulty,tuning);
                Vector2 q=b.Tick(true,.02f,speed,minimum,maximum,(frame/150)%2==0?1:-1,difficulty,tuning);
                Assert(p==q,"Arena seeded paths remain deterministic");
                Assert(p.x>=minimum.x-.0001f && p.x<=maximum.x+.0001f && p.y>=minimum.y-.0001f && p.y<=maximum.y+.0001f,"All four arena patterns stay bounded");
                Assert((p-before).sqrMagnitude<=.0601f*.0601f,"Arena path steps never teleport or exceed 3 m/s");
                if(pattern==ArenaMovementPattern.Depth) Assert(Math.Abs(p.x)<.0001f,"Depth pattern preserves its lateral lane");
                if(frame%100==0) Assert(a.Tick(false,1,speed,minimum,maximum,1,difficulty,tuning)==p,"Pause does not advance arena position or path timers");
                minDepth=Math.Min(minDepth,p.y);maxDepth=Math.Max(maxDepth,p.y);
            }
            Assert(maxDepth-minDepth>.5f,"Every supported arena pattern changes depth");
            a.Reset(round+1,1337,start);Assert(a.Position==start,"Round reset restores both arena coordinates");
        }
        Console.WriteLine("PASS 100 full X/Z rounds, four path modes, bounds, step caps, deterministic pause and reset");
    }
    static int Main(string[] args)
    {
        string root=args[0],output=args[1];
        try
        {
            Rounds(); Combos(); Touches(); Aim(); Manifest(output); Layout(output); Audio(root);
            MovingTargetPolicy(); AttachmentGeometry(); MovingTargetScene(root);
            ArcadeMovement();
            ArenaPaths();
            LicensedAssets(root);
            PreparedAvatar(root);
            File.WriteAllText(Path.Combine(output,"Checks.json"),"{\"result\":\"passed\",\"assertions\":"+assertions+",\"scope\":\"compiled code and asset checks; not device or rendered UI\"}");
            Console.WriteLine("PASS: "+assertions+" assertions. Native/device checks are separate.");
            return 0;
        }
        catch(Exception exception)
        {
            File.WriteAllText(Path.Combine(output,"Checks.json"),"{\"result\":\"failed\"}");
            Console.Error.WriteLine(exception); return 1;
        }
    }
}
