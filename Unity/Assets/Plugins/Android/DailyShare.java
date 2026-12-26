package com.micorlov.pokervsdealer;

import android.app.Activity;
import android.content.ClipData;
import android.content.Intent;
import android.net.Uri;
import androidx.core.content.FileProvider;
import com.unity3d.player.UnityPlayer;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;

public final class DailyShare extends FileProvider {
    public static boolean open(String text, byte[] image) throws IOException {
        Activity host = UnityPlayer.currentActivity;
        if (host == null || host.isFinishing()) return false;
        if (image.length == 0) {
            Intent message = new Intent(Intent.ACTION_SEND).setType("text/plain")
                .putExtra(Intent.EXTRA_TEXT, text);
            host.startActivity(Intent.createChooser(message, "Challenge a Friend"));
            return true;
        }
        File folder = new File(host.getCacheDir(), "daily-invites");
        if (!folder.isDirectory() && !folder.mkdirs()) return false;
        // A recipient may open the stream after the game resumes. Never reuse its URI.
        File[] older = folder.listFiles();
        if (older != null) for (File file : older)
            if (file.lastModified() < System.currentTimeMillis() - 86400000L) file.delete();
        File card = File.createTempFile("Maya-", ".png", folder);
        try (FileOutputStream out = new FileOutputStream(card)) {
            out.write(image);
        }
        Uri uri = getUriForFile(host, host.getPackageName()+".dailyshare", card);
        Intent send = new Intent(Intent.ACTION_SEND).setType("image/png")
            .putExtra(Intent.EXTRA_STREAM, uri)
            .putExtra(Intent.EXTRA_TEXT, text)
            .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
        send.setClipData(ClipData.newUri(host.getContentResolver(), "Maya’s Daily Challenge", uri));
        host.startActivity(Intent.createChooser(send, "Challenge a Friend"));
        return true;
    }
}
