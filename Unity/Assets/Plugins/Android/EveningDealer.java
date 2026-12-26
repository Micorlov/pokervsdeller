package com.micorlov.pokervsdealer;

import android.app.*;
import android.content.*;
import android.os.Build;
import android.util.Log;
import java.util.Calendar;
import java.util.Locale;

// No network or background service. Recompute local wall time after every alarm.
public final class EveningDealer extends BroadcastReceiver {
    private static final int ID = 2048;
    private static final String CHANNEL = "evening_dealer";
    private static final String FIRE = "com.micorlov.pokervsdealer.EVENING";
    private static SharedPreferences prefs(Context c) {
        return c.getSharedPreferences(CHANNEL, Context.MODE_PRIVATE);
    }
    private static NotificationManager manager(Context c) {
        return c.getSystemService(NotificationManager.class);
    }
    private static boolean allowed(Context c) {
        NotificationManager n = manager(c);
        if (!n.areNotificationsEnabled()) return false;
        if (Build.VERSION.SDK_INT >= 26) {
            NotificationChannel channel = n.getNotificationChannel(CHANNEL);
            if (channel != null && channel.getImportance() == NotificationManager.IMPORTANCE_NONE) return false;
        }
        return true;
    }
    public static boolean enabled(Context c) {
        return prefs(c).getBoolean("enabled", false) && allowed(c);
    }
    private static PendingIntent alarm(Context c) {
        Intent i = new Intent(c, EveningDealer.class).setAction(FIRE);
        return PendingIntent.getBroadcast(c, ID, i, PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_UPDATE_CURRENT);
    }
    private static void schedule(Context c, Calendar now) {
        Calendar next = (Calendar)now.clone();
        next.set(Calendar.HOUR_OF_DAY, 20);
        next.set(Calendar.MINUTE, 0);
        next.set(Calendar.SECOND, 0);
        next.set(Calendar.MILLISECOND, 0);
        if (!next.after(now)) next.add(Calendar.DAY_OF_MONTH, 1);
        c.getSystemService(AlarmManager.class).setAndAllowWhileIdle(
            AlarmManager.RTC_WAKEUP, next.getTimeInMillis(), alarm(c));
    }
    public static synchronized boolean setEnabled(Context c, boolean on, int chips) {
        if (on && Build.VERSION.SDK_INT >= 26)
            manager(c).createNotificationChannel(new NotificationChannel(CHANNEL,
                "Dealer invitations at 8 PM", NotificationManager.IMPORTANCE_DEFAULT));
        on = on && allowed(c);
        prefs(c).edit().putBoolean("enabled", on).putInt("chips", chips).apply();
        if (on) schedule(c, Calendar.getInstance());
        else {
            c.getSystemService(AlarmManager.class).cancel(alarm(c));
            manager(c).cancel(ID);
        }
        return on;
    }
    private static int date(Calendar now) {
        return now.get(Calendar.YEAR)*1000 + now.get(Calendar.DAY_OF_YEAR);
    }
    public static synchronized void collected(Context c) {
        Calendar now = Calendar.getInstance();
        if (now.get(Calendar.HOUR_OF_DAY) < 20) now.add(Calendar.DAY_OF_MONTH, -1);
        prefs(c).edit().putInt("last", date(now)).apply();
        manager(c).cancel(ID);
    }
    @Override public void onReceive(Context c, Intent intent) {
        synchronized (EveningDealer.class) {
            if (!enabled(c)) return;
            Calendar now = Calendar.getInstance();
            schedule(c, now);
            // Restoring after reboot/time changes should never send an extra alert.
            if (!FIRE.equals(intent.getAction()) || now.get(Calendar.HOUR_OF_DAY) < 20 ||
                    date(now) <= prefs(c).getInt("last", 0)) return;
            Intent launch = c.getPackageManager().getLaunchIntentForPackage(c.getPackageName());
            if (launch == null) return;
            launch.addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP | Intent.FLAG_ACTIVITY_CLEAR_TOP);
            PendingIntent open = PendingIntent.getActivity(c, ID, launch,
                PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
            boolean he = Locale.getDefault().getLanguage().matches("he|iw");
            int chips = prefs(c).getInt("chips",100);
            String[] lines = he ? new String[]{
                "שמרתי לך מקום ליד השולחן. מתנה של " + chips + " צ׳יפים מחכה לך. בא לך לשחק?",
                "ערב טוב! הכנתי לך " + chips + " צ׳יפים. נפגש בשולחן?",
                "הקלפים מוכנים ויש לך " + chips + " צ׳יפים במתנה. מתאים לך סיבוב?"
            } : new String[]{
                "I saved you a seat. Your " + chips + " chips are ready. Fancy a game?",
                "Good evening! I have " + chips + " chips for you. Meet me at the table?",
                "Cards are shuffled. Join me for a hand? Your " + chips + " chips are ready."
            };
            String body = lines[now.get(Calendar.DAY_OF_YEAR) % lines.length];
            Notification.Builder b = Build.VERSION.SDK_INT >= 26 ?
                new Notification.Builder(c,CHANNEL) : new Notification.Builder(c);
            int icon = c.getResources().getIdentifier("ic_dealer_spade","drawable",c.getPackageName());
            b.setSmallIcon(icon == 0 ? android.R.drawable.ic_dialog_info : icon)
                .setContentTitle(he ? "הדילרית שלך" : "Your dealer")
                .setContentText(body).setStyle(new Notification.BigTextStyle().bigText(body))
                .setContentIntent(open).setAutoCancel(true).setCategory(Notification.CATEGORY_REMINDER);
            if (Build.VERSION.SDK_INT >= 26) b.setTimeoutAfter(4*60*60*1000L);
            try {
                manager(c).notify(ID,b.build());
                prefs(c).edit().putInt("last",date(now)).apply();
            } catch (SecurityException denied) { Log.i("EveningDealer","Notifications disabled"); }
        }
    }
}
