package net.kdt.pojavlaunch;

import android.app.Activity;
import android.app.DownloadManager;
import android.content.Context;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.provider.Settings;
import android.widget.Toast;

import androidx.appcompat.app.AlertDialog;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.net.HttpURLConnection;
import java.lang.ref.WeakReference;
import java.net.URL;

/** Checks the latest Riven GitHub release and offers its signed Android APK. */
public final class RivenUpdateChecker {
    private static final String RELEASE_API = "https://api.github.com/repos/rivendeniz/Riven-Launcher-/releases/latest";
    private static final int INSTALL_PERMISSION_REQUEST = 2405;
    private static volatile Uri pendingInstall;
    private static volatile WeakReference<Activity> foreground = new WeakReference<>(null);
    private static volatile boolean checkStarted;

    private RivenUpdateChecker() { }

    public static void onActivityResumed(Activity activity) {
        foreground = new WeakReference<>(activity);
        resumeInstall(activity);
    }

    public static void onActivityPaused(Activity activity) {
        Activity current = foreground.get();
        if (current == activity) foreground = new WeakReference<>(null);
    }

    public static void check(Activity activity) {
        if (checkStarted || BuildConfig.DEBUG) return;
        checkStarted = true;
        new Thread(() -> findUpdate(activity), "riven-update-check").start();
    }

    private static void findUpdate(Activity activity) {
        HttpURLConnection connection = null;
        try {
            connection = (HttpURLConnection) new URL(RELEASE_API).openConnection();
            connection.setRequestProperty("Accept", "application/vnd.github+json");
            connection.setRequestProperty("User-Agent", "Riven-Launcher-Android");
            connection.setConnectTimeout(10000);
            connection.setReadTimeout(15000);
            if (connection.getResponseCode() != HttpURLConnection.HTTP_OK) return;
            StringBuilder body = new StringBuilder();
            try (BufferedReader reader = new BufferedReader(new InputStreamReader(connection.getInputStream()))) {
                String line;
                while ((line = reader.readLine()) != null) body.append(line);
            }
            JSONObject release = new JSONObject(body.toString());
            String tag = release.optString("tag_name", "").replaceFirst("^[vV]", "");
            if (!isNewer(tag, BuildConfig.VERSION_NAME)) return;
            JSONArray assets = release.optJSONArray("assets");
            if (assets == null) return;
            for (int i = 0; i < assets.length(); i++) {
                JSONObject asset = assets.optJSONObject(i);
                if (asset != null && "Riven-Android.apk".equals(asset.optString("name"))) {
                    String url = asset.optString("browser_download_url", "");
                    if (url.startsWith("https://github.com/")) {
                        activity.runOnUiThread(() -> offerUpdate(activity, tag, url));
                    }
                    return;
                }
            }
        } catch (Exception e) {
            android.util.Log.w("RivenUpdater", "Update check did not complete", e);
        } finally {
            if (connection != null) connection.disconnect();
        }
    }

    private static boolean isNewer(String candidate, String current) {
        try {
            String[] a = candidate.split("\\."), b = current.split("\\.");
            for (int i = 0; i < Math.max(a.length, b.length); i++) {
                int left = i < a.length ? Integer.parseInt(a[i].replaceAll("[^0-9].*$", "")) : 0;
                int right = i < b.length ? Integer.parseInt(b[i].replaceAll("[^0-9].*$", "")) : 0;
                if (left != right) return left > right;
            }
        } catch (Exception ignored) { }
        return false;
    }

    private static void offerUpdate(Activity activity, String version, String url) {
        if (activity.isFinishing() || activity.isDestroyed()) return;
        new AlertDialog.Builder(activity)
                .setTitle("Riven Launcher " + version)
                .setMessage("Yeni Android sürümü hazır. İndirip güncellemek ister misin?")
                .setNegativeButton("Daha sonra", (dialog, which) -> { })
                .setPositiveButton("İndir", (dialog, which) -> download(activity, version, url))
                .show();
    }

    private static void download(Activity activity, String version, String url) {
        try {
            DownloadManager manager = (DownloadManager) activity.getSystemService(Context.DOWNLOAD_SERVICE);
            DownloadManager.Request request = new DownloadManager.Request(Uri.parse(url))
                    .setTitle("Riven Launcher güncelleniyor")
                    .setDescription(version + " indiriliyor")
                    .setMimeType("application/vnd.android.package-archive")
                    .setNotificationVisibility(DownloadManager.Request.VISIBILITY_VISIBLE_NOTIFY_COMPLETED)
                    .setDestinationInExternalFilesDir(activity, Environment.DIRECTORY_DOWNLOADS, "Riven-Android-" + version + ".apk");
            long id = manager.enqueue(request);
            new Thread(() -> awaitDownload(activity, manager, id), "riven-update-download").start();
        } catch (Exception e) {
            Toast.makeText(activity, "Güncelleme indirilemedi: " + e.getMessage(), Toast.LENGTH_LONG).show();
        }
    }

    private static void awaitDownload(Activity activity, DownloadManager manager, long id) {
        for (int attempts = 0; attempts < 1200 && !activity.isFinishing(); attempts++) {
            DownloadManager.Query query = new DownloadManager.Query().setFilterById(id);
            try (Cursor cursor = manager.query(query)) {
                if (cursor != null && cursor.moveToFirst()) {
                    int status = cursor.getInt(cursor.getColumnIndexOrThrow(DownloadManager.COLUMN_STATUS));
                    if (status == DownloadManager.STATUS_SUCCESSFUL) {
                        Uri uri = manager.getUriForDownloadedFile(id);
                        activity.runOnUiThread(() -> {
                            Activity active = foreground.get();
                            if (active != null && !active.isFinishing()) beginInstall(active, uri);
                            else pendingInstall = uri;
                        });
                        return;
                    }
                    if (status == DownloadManager.STATUS_FAILED) {
                        int reason = cursor.getInt(cursor.getColumnIndexOrThrow(DownloadManager.COLUMN_REASON));
                        activity.runOnUiThread(() -> Toast.makeText(activity, "İndirme başarısız (" + reason + ")", Toast.LENGTH_LONG).show());
                        return;
                    }
                }
            } catch (Exception e) {
                android.util.Log.w("RivenUpdater", "Could not read download status", e);
                return;
            }
            try { Thread.sleep(1500); } catch (InterruptedException e) { Thread.currentThread().interrupt(); return; }
        }
    }

    private static void beginInstall(Activity activity, Uri uri) {
        if (uri == null || activity.isFinishing()) return;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O && !activity.getPackageManager().canRequestPackageInstalls()) {
            pendingInstall = uri;
            activity.startActivityForResult(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                    Uri.parse("package:" + activity.getPackageName())), INSTALL_PERMISSION_REQUEST);
            return;
        }
        install(activity, uri);
    }

    public static void resumeInstall(Activity activity) {
        Uri uri = pendingInstall;
        if (uri != null && (Build.VERSION.SDK_INT < Build.VERSION_CODES.O || activity.getPackageManager().canRequestPackageInstalls())) {
            pendingInstall = null;
            install(activity, uri);
        }
    }

    private static void install(Activity activity, Uri uri) {
        Intent intent = new Intent(Intent.ACTION_VIEW);
        intent.setDataAndType(uri, "application/vnd.android.package-archive");
        intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
        activity.startActivity(intent);
    }
}