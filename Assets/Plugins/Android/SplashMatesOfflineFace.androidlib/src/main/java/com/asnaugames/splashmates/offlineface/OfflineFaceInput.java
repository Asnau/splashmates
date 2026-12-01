package com.asnaugames.splashmates.offlineface;

import android.graphics.Bitmap;
import com.google.mediapipe.framework.image.BitmapImageBuilder;
import com.google.mediapipe.framework.image.MPImage;

/** MPImage owns its bitmap and recycles it on close. Never lend it a retained photo. */
final class OfflineFaceInput implements AutoCloseable {
    final MPImage image;
    private boolean closed;

    OfflineFaceInput(Bitmap source) {
        if (source == null || source.isRecycled()) throw new IllegalArgumentException("Invalid face input");
        Bitmap owned = source.copy(Bitmap.Config.ARGB_8888, false);
        if (owned == null) throw new IllegalStateException("Face input copy failed");
        try { image = new BitmapImageBuilder(owned).build(); }
        catch (RuntimeException | Error error) { owned.recycle(); throw error; }
    }

    @Override public void close() {
        if (!closed) { closed = true; image.close(); }
    }
}
