using PoeFormats;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using FFMpegCore;
using FFMpegCore.Enums;
using FFMpegCore.Pipes;
using System.Threading;
using System.Threading.Tasks;


public class AnimationComponent : MonoBehaviour
{
    enum Mode {
        noScreen,
        bounds,
        boundsFinish,
        render,
        renderFinish
    };

    [SerializeField]
    BoneComponent[] bones;

    Mode mode;
    string screenName;
    int renderSize;
    int screenSize;
    RenderTexture screenRT;
    Texture2D outTexture;
    Camera cam;
    int screenCount;

    SkinnedMeshRenderer renderer;

    [SerializeField]
    float maxTime;

    [SerializeField]
    float time;

    [SerializeField]
    float speed;

    Mesh bakeMesh;
    List<Vector3> bakeVerts;
    float uMin; float uMax; float vMin; float vMax;

    public string animationName;
    public string astPath;

    List<Texture2DVideoFrame> frames;

    Dictionary<Transform, List<Vector3>> attatchedMeshes;

    int crf;

    public void SetData(AstAnimation animation, string screenName = null, int renderSize = 512, int screenSize = 128, int crf = 32) {
        animationName = animation.name;
        this.renderer = gameObject.GetComponent<SkinnedMeshRenderer>();
        this.crf = crf;
        maxTime = animation.tracks[0].positionKeys[animation.tracks[0].positionKeys.Length - 1][0];

        bones = new BoneComponent[renderer.bones.Length];
        for (int i = 0; i < bones.Length; i++) {
            var boneComponent = renderer.bones[i].GetComponent<BoneComponent>();
            bones[i] = boneComponent;
            boneComponent.SetData(animation.tracks[i]);
        }


        if(screenName != null) {
            mode = Mode.bounds;
            this.screenName = screenName;
            this.renderSize = renderSize;
            this.screenSize = screenSize;
            screenCount = 0;
            cam = Camera.main;
            cam.transform.localPosition = Vector3.zero;
            cam.orthographicSize = 1;

            bakeMesh = new Mesh();
            bakeVerts = new List<Vector3>(renderer.sharedMesh.vertexCount);
            //for (int i = 0; i < renderer.sharedMesh.vertexCount; i++) bakeVerts.Add(Vector3.zero);
            uMin = float.MaxValue; uMax = float.MinValue;
            vMin = float.MaxValue; vMax = float.MinValue;
            frames = new List<Texture2DVideoFrame>();

        } else {
            speed = 30f;
        }

    }

    public void SetAttachmentData() {
        attatchedMeshes = new Dictionary<Transform, List<Vector3>>();
        foreach (var meshFilter in gameObject.GetComponentsInChildren<MeshFilter>()) {
            Transform t = meshFilter.transform;
            Mesh staticMesh = meshFilter.sharedMesh;
            List<Vector3> verts = new List<Vector3>(staticMesh.vertexCount);
            staticMesh.GetVertices(verts);
            attatchedMeshes[t] = verts;
            Debug.Log("ATTACHED MESH " + t.name);
        }
    }

    Vector3 AxisCorrect(Vector3 v) {
        return new Vector3(v.x, v.z * -1, v.y);
    }

    public void Update() {

        if(mode == Mode.bounds || mode == Mode.render) {
            time = screenCount / 2.0f;
            if (time >= maxTime) {
                time = 0;
                mode = (Mode)((int)mode + 1);
            }
        } else {
            time = time + (Time.deltaTime * speed);
            if (time >= maxTime) time -= maxTime;
        }

        for(int i = 0; i < bones.Length; i ++) {
            bones[i].UpdateAnim(time);
        }

        //if (mode == Mode.bounds) {
        //    renderer.BakeMesh(bakeMesh);
        //    bakeMesh.GetVertices(bakeVerts);

        //    for (int i = 0; i < bakeMesh.vertexCount; i++) {
        //        var pos = cam.WorldToViewportPoint(AxisCorrect(bakeVerts[i]));
        //        if (pos.x > uMax) uMax = pos.x;
        //        if (pos.x < uMin) uMin = pos.x;
        //        if (pos.y < vMin) vMin = pos.y;
        //        if (pos.y > vMax) vMax = pos.y;
        //    }

        //    foreach(Transform t in attatchedMeshes.Keys) {
        //        var verts = attatchedMeshes[t];
        //        for (int i = 0; i < verts.Count; i++) {
        //            var pos = cam.WorldToViewportPoint(t.TransformPoint(verts[i]));
        //            if (pos.x > uMax) uMax = pos.x;
        //            if (pos.x < uMin) uMin = pos.x;
        //            if (pos.y < vMin) vMin = pos.y;
        //            if (pos.y > vMax) vMax = pos.y;
        //        }
        //    }

        //    //if (screenCount > 0) bounds.Encapsulate(renderer.localBounds);
        //    screenCount++;
        //} else if (mode == Mode.boundsFinish) {

        //    Debug.Log($"({uMin},{vMin}) to ({uMax},{vMax})");

        //    cam.transform.localPosition = new Vector3(uMax + uMin, vMax + vMin, -500);
        //    cam.orthographicSize = MathF.Max(uMax - uMin, vMax - vMin) * 128 / 124;

        //    screenCount = 0;

        //    screenRT = new RenderTexture(renderSize, renderSize, 0, RenderTextureFormat.ARGB32);
        //    outTexture = new Texture2D(renderSize, renderSize, TextureFormat.ARGB32, false);
        //    cam.targetTexture = screenRT;

        //    mode = Mode.render;

        //} if(mode == Mode.render) {
        //    cam.Render();
        //    RenderTexture.active = cam.targetTexture;
        //    outTexture.ReadPixels(new Rect(0, 0, renderSize, renderSize), 0, 0, false);
        //    outTexture.Apply();
        //    frames.Add(new Texture2DVideoFrame(outTexture));
        //    //byte[] png = outTexture.EncodeToPNG();
        //    //File.WriteAllBytes($@"D:\testscreen\{screenCount}.png", png);
        //    screenCount++;

        //} else if (mode == Mode.renderFinish) {

        //    var videoFramesSource = new RawVideoPipeSource(GetFrames(frames)) {
        //        FrameRate = 60 //set source frame rate
        //    };
            
        //    FFMpegArguments
        //        .FromPipeInput(videoFramesSource)
        //        .OutputToFile(@$"D:\testscreen\{screenName}.avif", true, options => options
        //            .WithVideoCodec("libsvtav1")
        //            .WithVideoFilters(options => options.Mirror(Mirroring.Vertical))
        //            .Resize(screenSize, screenSize)
                    
        //            //.WithVideoFilters(filterOptions => filterOptions.Scale(128, 128))
        //            .WithConstantRateFactor(crf)
        //            //.WithSpeedPreset(Speed.Faster)
        //            .WithFastStart()).ProcessSynchronously();
                
        //    /*
        //    string ffmpegText = $"-y -framerate 60 -i \"D:\\testscreen\\%d.png\" -c:v libsvtav1 -vf scale=128:128 -crf 32 -preset 5 D:\\testscreen\\{screenName}.avif";
        //    using (System.Diagnostics.Process process = new System.Diagnostics.Process()) {
        //        process.StartInfo.FileName = @"D:\Programs\ffmpeg-2024-02-29-git-4a134eb14a-full_build\bin\ffmpeg.exe";
        //        process.StartInfo.Arguments = ffmpegText;
        //        process.Start();
        //        process.WaitForExit();
        //    }
        //    */
        //    //foreach (string file in Directory.EnumerateFiles(@"D:\testscreen", "*.png")) File.Delete(file);
        //    cam.targetTexture = null;
        //    Destroy(gameObject);
        //}
        


        //IEnumerable<IVideoFrame> GetFrames(List<Texture2DVideoFrame> frames) {
        //    for(int i = 0; i < frames.Count; i++) {
        //        yield return frames[i];
        //    }
        //}

    }

    class Texture2DVideoFrame : IVideoFrame {
        public int Width { get; private set; }

        public int Height { get; private set; }

        public string Format { get; private set; }

        byte[] data;

        public Texture2DVideoFrame(Texture2D tex) {
            Width = tex.width;
            Height = tex.height;
            Format = "argb";
            data = tex.GetRawTextureData();
        }
        
        public void Serialize(Stream pipe) {
            pipe.Write(data, 0, data.Length);
        }

        public async Task SerializeAsync(Stream stream, CancellationToken token) {;
            await stream.WriteAsync(data, 0, data.Length, token).ConfigureAwait(false);
        }
    }
}
