package com.flow.rushalerts;

import android.app.*;
import android.content.*;
import android.os.Build;

public final class RushAlerts extends BroadcastReceiver {
    private static final int ID = 7415;
    private static final String CHANNEL = "flow_food_rush";
    private static final String PREFS = "flow.rush.alerts";
    private static PendingIntent alarm(Context c) {
        return PendingIntent.getBroadcast(c, ID, new Intent(c,RushAlerts.class),
            PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }
    private static boolean enabled(Context c) {
        NotificationManager n=(NotificationManager)c.getSystemService(Context.NOTIFICATION_SERVICE);
        return n!=null && (Build.VERSION.SDK_INT<24 || n.areNotificationsEnabled()) &&
            (Build.VERSION.SDK_INT<33 || c.checkSelfPermission("android.permission.POST_NOTIFICATIONS")==0);
    }
    public static synchronized long cancel(Context c) {
        ((AlarmManager)c.getSystemService(Context.ALARM_SERVICE)).cancel(alarm(c));
        SharedPreferences p=c.getSharedPreferences(PREFS,0);
        p.edit().remove("fire").apply();
        ((NotificationManager)c.getSystemService(Context.NOTIFICATION_SERVICE)).cancel(ID);
        return p.getLong("last",0);
    }
    public static synchronized void schedule(Context c,long fire,long expiry,String key,String title,String body) {
        cancel(c);
        if(!enabled(c) || fire>=expiry || fire<=System.currentTimeMillis())return;
        c.getSharedPreferences(PREFS,0).edit().putLong("fire",fire).putLong("expiry",expiry)
            .putString("key",key).putString("title",title).putString("body",body).apply();
        AlarmManager am=(AlarmManager)c.getSystemService(Context.ALARM_SERVICE);
        am.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,fire,alarm(c));
    }
    @Override public void onReceive(Context c,Intent ignored) {
        synchronized(RushAlerts.class) {
            SharedPreferences p=c.getSharedPreferences(PREFS,0);
            long now=System.currentTimeMillis(),fire=p.getLong("fire",0);
            if(fire==0 || now<fire || now>=p.getLong("expiry",0) || !enabled(c))return;
            int hour=java.util.Calendar.getInstance().get(java.util.Calendar.HOUR_OF_DAY);
            if(hour>=22 || hour<7)return;
            NotificationManager n=(NotificationManager)c.getSystemService(Context.NOTIFICATION_SERVICE);
            Notification.Builder b;
            if(Build.VERSION.SDK_INT>=26) {
                n.createNotificationChannel(new NotificationChannel(CHANNEL,"Food Rush",NotificationManager.IMPORTANCE_DEFAULT));
                if(n.getNotificationChannel(CHANNEL).getImportance()==NotificationManager.IMPORTANCE_NONE)return;
                b=new Notification.Builder(c,CHANNEL);
            } else b=new Notification.Builder(c);
            Intent launch=c.getPackageManager().getLaunchIntentForPackage(c.getPackageName());
            if(launch==null)return;
            launch.putExtra("flow_notification",p.getString("key",""));
            b.setSmallIcon(c.getApplicationInfo().icon).setContentTitle(p.getString("title",""))
                .setContentText(p.getString("body","")).setAutoCancel(true)
                .setContentIntent(PendingIntent.getActivity(c,ID,launch,PendingIntent.FLAG_UPDATE_CURRENT|PendingIntent.FLAG_IMMUTABLE));
            try {
                n.notify(ID,b.build());
                p.edit().remove("fire").putLong("last",now).apply();
            } catch(SecurityException denied) { /* Permission revoked while posting. */ }
        }
    }
}
