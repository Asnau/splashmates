package com.asnaugames.splashmates.offlineface;

import android.graphics.Bitmap;
import com.google.mediapipe.framework.image.BitmapImageBuilder;
import com.google.mediapipe.framework.image.MPImage;
import java.nio.file.Files;
import java.nio.file.Path;

public final class OfflineFaceInputChecks {
    static int passed;
    static void check(boolean condition,String name){if(!condition)throw new AssertionError(name);passed++;}
    public static void main(String[] args)throws Exception{
        // Execute the actual cached MediaPipe implementation, not a replacement MPImage.
        Bitmap legacy=new Bitmap(64,64,0xffaabbcc);
        try(MPImage image=new BitmapImageBuilder(legacy).build()){}
        check(legacy.isRecycled(),"Old borrowed-bitmap path reproduces SDK recycle behavior");
        boolean reproduced=false;
        try{legacy.getPixel(0,0);}catch(IllegalStateException expected){reproduced=true;}
        check(reproduced,"Old post-inference pixel access fails");

        Bitmap source=new Bitmap(64,64,0xff123456);
        for(int i=0;i<7;i++){
            OfflineFaceInput input=new OfflineFaceInput(source);
            Bitmap owned=Bitmap.lastCopy;
            check(owned!=source,"Inference owns a distinct bitmap");
            check(input.image.getWidth()==64&&input.image.getHeight()==64,"Image dimensions retained");
            check(owned.getPixel(0,0)==source.getPixel(0,0),"Pixels retained");
            input.close();input.close();
            check(owned.isRecycled(),"SDK releases temporary input");
            check(!source.isRecycled()&&source.getPixel(0,0)==0xff123456,"Source usable after each detection");
        }
        try(OfflineFaceInput input=new OfflineFaceInput(source)){throw new IllegalStateException("Synthetic detector failure");}
        catch(IllegalStateException expected){}
        check(Bitmap.lastCopy.isRecycled()&&!source.isRecycled(),"Detector exception releases only temporary bitmap");
        source.recycle();boolean rejected=false;
        try{new OfflineFaceInput(source);}catch(IllegalArgumentException expected){rejected=true;}
        check(rejected,"Reject recycled input");
        rejected=false;try{new OfflineFaceInput(null);}catch(IllegalArgumentException expected){rejected=true;}
        check(rejected,"Reject missing input");
        Files.writeString(Path.of(args[0],"OfflineFaceInputChecks.json"),"{\"passed\":"+passed+",\"scope\":\"Real cached MediaPipe image ownership with JVM Android bitmap fixture; not device inference or codec validation\"}");
        System.out.println("Offline face input ownership checks passed: "+passed);
    }
}
