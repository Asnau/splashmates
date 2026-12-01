package com.asnaugames.splashmates.offlineface;

import android.app.Activity;
import android.content.Intent;
import android.os.Build;
import android.os.Bundle;

// Own activity avoids replacing Unity's Activity/GameActivity and requests no gallery permission.
public final class PhotoPickerActivity extends Activity {
    private int operation;
    @Override public void onCreate(Bundle saved) {
        super.onCreate(saved);
        operation = getIntent().getIntExtra("operation", 0);
        if (!OfflineFaceBridge.isCurrent(operation)) { finish(); return; }
        if (saved != null) return; // The system retains the outstanding activity result.
        Intent picker = null;
        if (Build.VERSION.SDK_INT >= 33) {
            Intent candidate = new Intent("android.provider.action.PICK_IMAGES");
            candidate.setType("image/*");
            if (candidate.resolveActivity(getPackageManager()) != null) picker = candidate;
        }
        if (picker == null) {
            picker = new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE);
            picker.setType("image/*");
            picker.putExtra(Intent.EXTRA_MIME_TYPES, new String[]{"image/jpeg", "image/png"});
        }
        try { startActivityForResult(picker, 71); }
        catch (Exception unavailable) { OfflineFaceBridge.fail(operation, "PickerUnavailable"); finish(); }
    }
    @Override protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (request != 71) return;
        if (result == RESULT_OK && data != null && data.getData() != null)
            OfflineFaceBridge.read(getApplicationContext(), operation, data.getData());
        else OfflineFaceBridge.selectionCancelled(operation);
        finish();
    }
}
