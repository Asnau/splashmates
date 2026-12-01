package com.asnaugames.splashmates.offlineface;

// Shared by the actual decoder and desktop Java tests; decoding remains the platform codec's job.
public final class OfflineImageRules {
    public static boolean supportedHeader(byte[] data) {
        if (data == null || data.length < 8) return false;
        boolean jpeg=(data[0]&255)==255 && (data[1]&255)==216 && (data[2]&255)==255;
        boolean png=(data[0]&255)==137 && data[1]==80 && data[2]==78 && data[3]==71 && data[4]==13 && data[5]==10 && data[6]==26 && data[7]==10;
        return jpeg || png;
    }
    public static String dimensionError(int width,int height) {
        if(width<32 || height<32) return "UnsupportedImage";
        if(width>8192 || height>8192 || (long)width*height>20000000) return "TooLarge";
        return null;
    }
    public static int sampleSize(int width,int height) {
        int sample=1;
        while(Math.max(width,height)/sample>1024) sample*=2;
        return sample;
    }
}
