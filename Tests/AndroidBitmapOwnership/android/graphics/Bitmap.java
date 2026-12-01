package android.graphics;

/** JVM ownership fixture only; this does not exercise Android's bitmap codec. */
public final class Bitmap {
    public enum Config { ALPHA_8, RGB_565, ARGB_4444, ARGB_8888, RGBA_F16, HARDWARE }
    private boolean recycled;
    private final int width, height, pixel;
    public static Bitmap lastCopy;
    public Bitmap(int width,int height,int pixel){this.width=width;this.height=height;this.pixel=pixel;}
    private void requireLive(){if(recycled)throw new IllegalStateException("Bitmap is recycled");}
    public Config getConfig(){return Config.ARGB_8888;}
    public int getWidth(){return width;}
    public int getHeight(){return height;}
    public int getPixel(int x,int y){requireLive();return pixel;}
    public boolean isRecycled(){return recycled;}
    public void recycle(){recycled=true;}
    public Bitmap copy(Config config,boolean mutable){requireLive();lastCopy=new Bitmap(width,height,pixel);return lastCopy;}
}
