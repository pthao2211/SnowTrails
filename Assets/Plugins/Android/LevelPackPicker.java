package com.snowtrails.debug;

import android.app.Activity;
import android.app.Fragment;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import com.unity3d.player.UnityPlayer;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;

/** Uses Android's document picker; no broad storage permission is requested. */
public final class LevelPackPicker {
    public static void open(final String receiver, final String callback) {
        final Activity activity = UnityPlayer.currentActivity;
        activity.runOnUiThread(new Runnable() { public void run() {
            Picker fragment = new Picker();
            Bundle args = new Bundle(); args.putString("receiver", receiver); args.putString("callback", callback); fragment.setArguments(args);
            activity.getFragmentManager().beginTransaction().add(fragment, "SnowTrailsLevelPack").commitAllowingStateLoss();
        }});
    }
    public static class Picker extends Fragment {
        @Override public void onCreate(Bundle state) {
            super.onCreate(state);
            if (state == null) {
                Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
                intent.setType("*/*"); intent.addCategory(Intent.CATEGORY_OPENABLE);
                try { startActivityForResult(intent, 741); } catch (Exception e) { finish("!ERROR!File picker is unavailable."); }
            }
        }
        @Override public void onActivityResult(int request, int result, Intent data) {
            super.onActivityResult(request, result, data); if (request != 741) return;
            if (result != Activity.RESULT_OK || data == null || data.getData() == null) { finish("!CANCEL!"); return; }
            Uri uri = data.getData();
            try (InputStream input = getActivity().getContentResolver().openInputStream(uri); ByteArrayOutputStream bytes = new ByteArrayOutputStream()) {
                if (input == null) throw new Exception("Empty document");
                byte[] buffer = new byte[8192]; int count;
                while ((count = input.read(buffer)) != -1) { if (bytes.size() + count > 8 * 1024 * 1024) throw new Exception("Level pack exceeds 8 MB"); bytes.write(buffer, 0, count); }
                finish(bytes.toString("UTF-8"));
            } catch (Exception e) { finish("!ERROR!Cannot read this JSON level pack."); }
        }
        private void finish(String value) {
            Bundle args = getArguments(); UnityPlayer.UnitySendMessage(args.getString("receiver"), args.getString("callback"), value);
            if (getActivity() != null) getActivity().getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
        }
    }
}
