import com.asnaugames.splashmates.offlineface.OfflineImageRules;
import java.nio.file.Files;
import java.nio.file.Path;

public final class OfflineImageRulesChecks {
    private static int passed;
    private static void check(boolean value,String name){if(!value)throw new IllegalStateException(name);passed++;}
    public static void main(String[] args)throws Exception {
        check(!OfflineImageRules.supportedHeader(null),"Missing input");
        check(!OfflineImageRules.supportedHeader(new byte[3]),"Truncated input");
        check(!OfflineImageRules.supportedHeader(new byte[]{71,73,70,56,57,97,0,0}),"GIF rejected");
        check(OfflineImageRules.supportedHeader(new byte[]{(byte)255,(byte)216,(byte)255,0,0,0,0,0}),"JPEG signature; actual codec still validates content");
        check(OfflineImageRules.supportedHeader(new byte[]{(byte)137,80,78,71,13,10,26,10}),"PNG signature");
        check("UnsupportedImage".equals(OfflineImageRules.dimensionError(0,512)),"Invalid decoder dimensions");
        check("TooLarge".equals(OfflineImageRules.dimensionError(8193,32)),"Oversize side");
        check("TooLarge".equals(OfflineImageRules.dimensionError(5000,5000)),"Pixel budget");
        check("TooLarge".equals(OfflineImageRules.dimensionError(Integer.MAX_VALUE,Integer.MAX_VALUE)),"Overflow-safe dimensions");
        check(OfflineImageRules.dimensionError(4000,5000)==null,"Exact20MP boundary");
        for(int width=32;width<=8192;width+=137){int sample=OfflineImageRules.sampleSize(width,32);check(width/sample<=1024 && (sample&(sample-1))==0,"Bounded power-of-two decode");}
        Files.writeString(Path.of(args[0],"OfflineImageRulesChecks.json"),"{\"passed\":"+passed+",\"scope\":\"Actual pure Java header/dimension/downsampling rules; not Android codec or inference\"}");
        System.out.println("Offline Java image rules passed: "+passed);
    }
}
