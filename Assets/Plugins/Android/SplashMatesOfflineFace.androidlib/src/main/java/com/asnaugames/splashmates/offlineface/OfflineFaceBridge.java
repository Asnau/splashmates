package com.asnaugames.splashmates.offlineface;

import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Matrix;
import android.graphics.Rect;
import android.graphics.BitmapRegionDecoder;
import android.graphics.ColorSpace;
import androidx.exifinterface.media.ExifInterface;
import android.net.Uri;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Base64;
import com.unity3d.player.UnityPlayer;
import com.google.mediapipe.tasks.core.BaseOptions;
import com.google.mediapipe.tasks.core.Delegate;
import com.google.mediapipe.tasks.vision.core.RunningMode;
import com.google.mediapipe.tasks.vision.facelandmarker.FaceLandmarker;
import com.google.mediapipe.tasks.vision.facelandmarker.FaceLandmarkerResult;
import com.google.mediapipe.tasks.components.containers.NormalizedLandmark;
import org.json.JSONArray;
import org.json.JSONObject;
import java.io.ByteArrayInputStream;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.io.IOException;
import java.util.List;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public final class OfflineFaceBridge {
    private static final ExecutorService worker = Executors.newSingleThreadExecutor(r -> new Thread(r, "SplashMatesLocalFace"));
    private static final Handler main = new Handler(Looper.getMainLooper());
    private static volatile int current;
    private static volatile String receiver;
    // Bitmap ownership is restricted to the worker. Cancellation never recycles an in-flight input.
    private static Prepared prepared;
    private static final class Prepared {
        final int id; final Context context; final Bitmap bitmap; final byte[] encoded;
        final int originalWidth,originalHeight,orientation;
        Prepared(int id,Context context,Bitmap bitmap,byte[] encoded,int width,int height,int orientation){this.id=id;this.context=context;this.bitmap=bitmap;this.encoded=encoded;originalWidth=width;originalHeight=height;this.orientation=orientation;}
    }
    private static final class ImageFailure extends IOException {
        final String code;
        ImageFailure(String code) { this.code=code; }
    }
    public static boolean isCurrent(int id) { return id != 0 && current == id; }
    public static void choose(Activity activity, int id, String target) {
        current=id; receiver=target;
        worker.execute(OfflineFaceBridge::release);
        activity.runOnUiThread(() -> {
            if (!isCurrent(id)) return;
            try { activity.startActivity(new Intent(activity, PhotoPickerActivity.class).putExtra("operation", id)); }
            catch (Exception error) { fail(id, "PickerUnavailable"); }
        });
    }
    public static void cancel(int id) {
        if (current != id) return;
        current=0;
        worker.execute(() -> { if (prepared != null && prepared.id == id) release(); });
    }
    private static void release() {
        if (prepared != null) { prepared.bitmap.recycle(); prepared=null; }
    }
    public static void selectionCancelled(int id) { send(id, "cancelled", null); }
    public static void fail(int id, String code) {
        try { JSONObject json = new JSONObject().put("error", code); send(id, "error", json); }
        catch (Exception ignored) { /* Never log photographs, URIs or native errors. */ }
    }
    private static void send(int id, String stage, JSONObject extra) {
        if (!isCurrent(id)) return;
        final String target=receiver;
        try {
            JSONObject json=extra == null ? new JSONObject() : extra;
            json.put("operation", id).put("stage", stage);
            final String payload=json.toString();
            main.post(() -> { if (isCurrent(id)) UnityPlayer.UnitySendMessage(target, "OnOfflineFaceEvent", payload); });
        } catch (Exception ignored) { }
    }
    public static void read(Context context, int id, Uri uri) {
        if (!isCurrent(id)) return;
        send(id, "decoding", null);
        worker.execute(() -> {
            Bitmap decoded=null, oriented=null;
            try {
                if (!isCurrent(id)) return;
                byte[] bytes;
                long deadline=SystemClock.elapsedRealtime()+15000;
                try (InputStream input=context.getContentResolver().openInputStream(uri);
                     ByteArrayOutputStream output=new ByteArrayOutputStream()) {
                    if (input == null) throw new ImageFailure("UnsupportedImage");
                    byte[] buffer=new byte[16384]; int count;
                    while ((count=input.read(buffer)) != -1) {
                        if (!isCurrent(id)) return;
                        if (SystemClock.elapsedRealtime()>deadline) throw new ImageFailure("ReadTimeout");
                        if ((long)output.size()+count>10485760) throw new ImageFailure("TooLarge");
                        output.write(buffer,0,count);
                    }
                    bytes=output.toByteArray();
                }
                if (!OfflineImageRules.supportedHeader(bytes)) throw new ImageFailure("UnsupportedImage");
                BitmapFactory.Options bounds=new BitmapFactory.Options(); bounds.inJustDecodeBounds=true;
                BitmapFactory.decodeByteArray(bytes,0,bytes.length,bounds);
                String dimensionError=OfflineImageRules.dimensionError(bounds.outWidth,bounds.outHeight);
                if (dimensionError != null) throw new ImageFailure(dimensionError);
                if (!"image/jpeg".equals(bounds.outMimeType) && !"image/png".equals(bounds.outMimeType)) throw new ImageFailure("UnsupportedImage");
                BitmapFactory.Options options=new BitmapFactory.Options(); options.inPreferredConfig=Bitmap.Config.ARGB_8888;
                options.inPreferredColorSpace=ColorSpace.get(ColorSpace.Named.SRGB);
                options.inSampleSize=OfflineImageRules.sampleSize(bounds.outWidth,bounds.outHeight);
                decoded=BitmapFactory.decodeByteArray(bytes,0,bytes.length,options);
                if (decoded == null) throw new ImageFailure("UnsupportedImage");
                int orientation;
                try (InputStream exif=new ByteArrayInputStream(bytes)) { orientation=new ExifInterface(exif).getAttributeInt(ExifInterface.TAG_ORIENTATION,1); }
                Matrix rotate=orientationMatrix(orientation);
                oriented=Bitmap.createBitmap(decoded,0,0,decoded.getWidth(),decoded.getHeight(),rotate,true);
                if (oriented != decoded) { decoded.recycle(); decoded=null; }
                if (!isCurrent(id)) return;
                Bitmap thumb=Bitmap.createScaledBitmap(oriented,Math.max(1,oriented.getWidth()*512/Math.max(oriented.getWidth(),oriented.getHeight())),Math.max(1,oriented.getHeight()*512/Math.max(oriented.getWidth(),oriented.getHeight())),true);
                String preview;
                try (ByteArrayOutputStream encoded=new ByteArrayOutputStream()) {
                    thumb.compress(Bitmap.CompressFormat.JPEG,85,encoded);
                    preview=Base64.encodeToString(encoded.toByteArray(),Base64.NO_WRAP);
                } finally { if (thumb != oriented) thumb.recycle(); }
                release(); prepared=new Prepared(id,context.getApplicationContext(),oriented,bytes,bounds.outWidth,bounds.outHeight,orientation); oriented=null; decoded=null;
                JSONObject result=new JSONObject().put("width",prepared.bitmap.getWidth()).put("height",prepared.bitmap.getHeight()).put("preview",preview);
                send(id,"preview",result);
            } catch (ImageFailure error) { fail(id,error.code); }
              catch (OutOfMemoryError memory) { fail(id,"TooLarge"); }
              catch (Exception error) { fail(id,"UnsupportedImage"); }
            finally {
                if (oriented != null && !oriented.isRecycled()) oriented.recycle();
                if (decoded != null && !decoded.isRecycled()) decoded.recycle();
                if (!isCurrent(id) && prepared != null && prepared.id == id) release();
            }
        });
    }
    static Matrix orientationMatrix(int orientation) {
        Matrix matrix=new Matrix();
        switch (orientation) {
            case 2: matrix.setScale(-1,1); break;
            case 3: matrix.setRotate(180); break;
            case 4: matrix.setScale(1,-1); break;
            case 5: matrix.setRotate(90); matrix.postScale(-1,1); break;
            case 6: matrix.setRotate(90); break;
            case 7: matrix.setRotate(-90); matrix.postScale(-1,1); break;
            case 8: matrix.setRotate(-90); break;
            default: break;
        }
        return matrix;
    }
    public static void measure(int id) {
        worker.execute(() -> {
            if (!isCurrent(id) || prepared == null || prepared.id != id) return;
            Bitmap faceBitmap=null;String phase="model";
            try {
                BaseOptions base=BaseOptions.builder().setDelegate(Delegate.CPU).setModelAssetPath("face_landmarker.task").build();
                FaceLandmarker.FaceLandmarkerOptions options=FaceLandmarker.FaceLandmarkerOptions.builder()
                    .setBaseOptions(base).setRunningMode(RunningMode.IMAGE).setNumFaces(2)
                    .setMinFaceDetectionConfidence(.5f).setMinFacePresenceConfidence(.5f)
                    .setOutputFaceBlendshapes(true).setOutputFacialTransformationMatrixes(true).build();
                long started=SystemClock.elapsedRealtime();
                FaceLandmarkerResult result;int attempts=1;
                try (FaceLandmarker engine=FaceLandmarker.createFromOptions(prepared.context,options)) {
                    phase="detect-full";result=detect(engine,prepared.bitmap);int count=result.faceLandmarks().size();
                    if(count>1)throw new ImageFailure("MultipleFaces");
                    float[] candidate=count==1?box(result,0,new float[]{0,0,1,1}):null;
                    if(count==0){
                        send(id,"searching",null);long deadline=SystemClock.elapsedRealtime()+2000;
                        for(float[] tile:OfflineFaceCropRules.SEARCH){
                            if(!isCurrent(id))return;
                            if(SystemClock.elapsedRealtime()>=deadline)throw new ImageFailure("RetryBudgetExceeded");
                            Rect rect=pixelRect(tile,prepared.bitmap.getWidth(),prepared.bitmap.getHeight());
                            Bitmap crop=Bitmap.createBitmap(prepared.bitmap,rect.left,rect.top,rect.width(),rect.height());
                            try {
                                phase="detect-retry";FaceLandmarkerResult found=detect(engine,crop);attempts++;
                                float[] actual={(float)rect.left/prepared.bitmap.getWidth(),(float)rect.top/prepared.bitmap.getHeight(),(float)rect.right/prepared.bitmap.getWidth(),(float)rect.bottom/prepared.bitmap.getHeight()};
                                if(found.faceLandmarks().size()>1)throw new ImageFailure("MultipleFaces");
                                if(found.faceLandmarks().size()==1){
                                    float[] next=null;
                                    try{next=box(found,0,actual);}catch(ImageFailure clipped){if(!clipped.code.equals("FaceOutsideImage"))throw clipped;}
                                    if(next!=null){if(candidate==null)candidate=next;else if(!OfflineFaceCropRules.sameFace(candidate,next))throw new ImageFailure("MultipleFaces");}
                                }
                            } finally{if(crop!=prepared.bitmap)crop.recycle();}
                        }
                    }
                    if(candidate==null)throw new ImageFailure("NoFaceAfterRetry");
                    if(!isCurrent(id))return;
                    send(id,"cropping",null);phase="crop";
                    faceBitmap=decodeFace(prepared,OfflineFaceCropRules.padded(candidate));
                    phase="detect-crop";result=detect(engine,faceBitmap);attempts++;
                    if(result.faceLandmarks().size()>1)throw new ImageFailure("MultipleFaces");
                    if(result.faceLandmarks().size()!=1)throw new ImageFailure("FaceCropFailed");
                }
                if(!isCurrent(id))return;
                phase="encode-result";
                int width=faceBitmap.getWidth(),height=faceBitmap.getHeight();
                JSONObject message=new JSONObject().put("width",width).put("height",height).put("preview",preview(faceBitmap))
                    .put("faces",result.faceLandmarks().size()).put("attempts",attempts).put("nativeMillis",SystemClock.elapsedRealtime()-started);
                if (result.faceLandmarks().size()==1) {
                    JSONArray points=new JSONArray();
                    for (NormalizedLandmark point:result.faceLandmarks().get(0)) points.put(point.x()).put(point.y()).put(point.z());
                    message.put("landmarks",points);
                    if (result.faceBlendshapes().isPresent()) {
                        JSONArray scores=new JSONArray();
                        for (var category:result.faceBlendshapes().get().get(0)) scores.put(category.score());
                        message.put("blendshapes",scores);
                    }
                    if (result.facialTransformationMatrixes().isPresent()) {
                        JSONArray matrix=new JSONArray();
                        for (float number:result.facialTransformationMatrixes().get().get(0)) matrix.put(number);
                        message.put("matrix",matrix);
                    }
                }
                send(id,"measured",message);
            } catch (ImageFailure error) {fail(id,error.code);}
              catch (OutOfMemoryError memory) { fail(id,"MemoryLimit"); }
              catch (Exception error) { nativeFailure(id,phase,error); }
              catch (LinkageError library) { fail(id,"ModelUnavailable"); }
            finally { if(faceBitmap!=null)faceBitmap.recycle();if (prepared != null && prepared.id == id) release(); }
        });
    }
    private static FaceLandmarkerResult detect(FaceLandmarker engine,Bitmap bitmap){
        try(OfflineFaceInput input=new OfflineFaceInput(bitmap)){return engine.detect(input.image);}
    }
    private static void nativeFailure(int id,String phase,Exception error){
        String code=phase.equals("model")?"ModelUnavailable":phase.equals("crop")?"FaceCropFailed":"NativeInferenceFailed";
        String type=error.getClass().getSimpleName();
        if(!type.matches("[A-Za-z0-9_]{1,64}"))type="Exception";
        // Class and fixed stage only: no exception messages, photo pixels, paths or URIs.
        android.util.Log.e("SplashMatesLocalFace",phase+"/"+type);
        try{send(id,"error",new JSONObject().put("error",code).put("nativePhase",phase).put("nativeError",type));}
        catch(Exception ignored){fail(id,code);}
    }
    private static float[] box(FaceLandmarkerResult result,int index,float[] tile)throws ImageFailure{
        float l=1,t=1,r=0,b=0;
        for(NormalizedLandmark p:result.faceLandmarks().get(index)){
            if(!Float.isFinite(p.x())||!Float.isFinite(p.y())||!Float.isFinite(p.z()))throw new ImageFailure("InvalidLandmarks");
            if(p.x()<0||p.x()>1||p.y()<0||p.y()>1)throw new ImageFailure("FaceOutsideImage");
            float[] xy=OfflineFaceCropRules.toFull(tile,p.x(),p.y());l=Math.min(l,xy[0]);r=Math.max(r,xy[0]);t=Math.min(t,xy[1]);b=Math.max(b,xy[1]);
        }
        return new float[]{l,t,r,b};
    }
    private static Rect pixelRect(float[] box,int width,int height){int l=Math.max(0,(int)Math.floor(box[0]*width)),t=Math.max(0,(int)Math.floor(box[1]*height));int r=Math.min(width,(int)Math.ceil(box[2]*width)),b=Math.min(height,(int)Math.ceil(box[3]*height));return new Rect(l,t,Math.max(l+1,r),Math.max(t+1,b));}
    private static Bitmap decodeFace(Prepared source,float[] box)throws Exception{
        Rect rect=pixelRect(OfflineFaceCropRules.rawRect(source.orientation,box),source.originalWidth,source.originalHeight);
        if(Math.min(rect.width(),rect.height())<128)throw new ImageFailure("FaceTooSmall");
        BitmapFactory.Options options=new BitmapFactory.Options();options.inPreferredConfig=Bitmap.Config.ARGB_8888;options.inSampleSize=OfflineImageRules.sampleSize(rect.width(),rect.height());
        options.inPreferredColorSpace=ColorSpace.get(ColorSpace.Named.SRGB);
        BitmapRegionDecoder decoder=BitmapRegionDecoder.newInstance(source.encoded,0,source.encoded.length,false);Bitmap raw=null;
        try{raw=decoder.decodeRegion(rect,options);if(raw==null)throw new ImageFailure("FaceCropFailed");Bitmap oriented=Bitmap.createBitmap(raw,0,0,raw.getWidth(),raw.getHeight(),orientationMatrix(source.orientation),true);if(oriented!=raw)raw.recycle();raw=null;return oriented;}
        finally{decoder.recycle();if(raw!=null)raw.recycle();}
    }
    private static String preview(Bitmap source)throws IOException{
        int longest=Math.max(source.getWidth(),source.getHeight());float scale=Math.min(1,512f/longest);
        Bitmap image=Bitmap.createScaledBitmap(source,Math.max(1,Math.round(source.getWidth()*scale)),Math.max(1,Math.round(source.getHeight()*scale)),true);
        try(ByteArrayOutputStream output=new ByteArrayOutputStream()){
            for(int quality:new int[]{95,90,85}){output.reset();if(!image.compress(Bitmap.CompressFormat.JPEG,quality,output))throw new ImageFailure("FaceCropFailed");if(output.size()<=280000)return Base64.encodeToString(output.toByteArray(),Base64.NO_WRAP);}
            throw new ImageFailure("FaceCropFailed");
        }
        finally{if(image!=source)image.recycle();}
    }
}
