import com.asnaugames.splashmates.offlineface.OfflineFaceCropRules;
public final class OfflineFaceCropRulesChecks {
    static int count;
    static void check(boolean value,String name){if(!value)throw new IllegalStateException(name);count++;}
    static void near(float a,float b,String name){check(Math.abs(a-b)<.00001f,name);}
    public static void main(String[] args)throws Exception{
        float[][] expected={{.2f,.3f},{.8f,.3f},{.8f,.7f},{.2f,.7f},{.3f,.2f},{.3f,.8f},{.7f,.8f},{.7f,.2f}};
        for(int o=1;o<=8;o++){
            float[] point=OfflineFaceCropRules.rawPoint(o,.2f,.3f);near(point[0],expected[o-1][0],"EXIF "+o+" x");near(point[1],expected[o-1][1],"EXIF "+o+" y");
            float[] rect=OfflineFaceCropRules.rawRect(o,new float[]{.1f,.2f,.4f,.6f});
            near((rect[2]-rect[0])*(rect[3]-rect[1]),.12f,"Orientation preserves normalized crop area");
            check(rect[0]>=0&&rect[1]>=0&&rect[2]<=1&&rect[3]<=1,"Crop stays in source bounds");
        }
        float[] point=OfflineFaceCropRules.toFull(new float[]{.4f,.2f,.8f,.6f},.25f,.75f);near(point[0],.5f,"Crop offset and X scale");near(point[1],.5f,"Crop offset and Y scale");
        check(OfflineFaceCropRules.SEARCH.length==5,"At most five scan retries");
        for(float[] tile:OfflineFaceCropRules.SEARCH)check(tile[0]>=0&&tile[1]>=0&&tile[2]<=1&&tile[3]<=1&&tile[2]>tile[0]&&tile[3]>tile[1],"Valid bounded tile");
        check(OfflineFaceCropRules.sameFace(new float[]{.3f,.2f,.5f,.5f},new float[]{.31f,.21f,.51f,.51f}),"Repeated tile view deduplicated");
        check(!OfflineFaceCropRules.sameFace(new float[]{.3f,.2f,.5f,.5f},new float[]{.5f,.2f,.7f,.5f}),"Adjacent subjects remain distinct");
        check(!OfflineFaceCropRules.sameFace(new float[]{.1f,.1f,.2f,.2f},new float[]{.6f,.6f,.7f,.7f}),"Distant subjects remain distinct");
        float[] padded=OfflineFaceCropRules.padded(new float[]{0,.01f,.2f,.25f});check(padded[0]==0&&padded[1]==0&&padded[2]>.2f&&padded[3]>.25f,"Edge crop padding bounded");
        System.out.println("Offline face crop geometry passed: "+count+" checks; Android codec/inference remain native/device tests.");
        if(args.length>0)java.nio.file.Files.writeString(java.nio.file.Path.of(args[0],"OfflineFaceCropRulesChecks.json"),"{\"passed\":"+count+",\"scope\":\"Pure crop/deduplication/EXIF coordinate geometry, not Android codec or inference\"}");
    }
}
