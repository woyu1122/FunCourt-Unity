package tw.funcourt.media;
import android.app.*;import android.content.*;import android.os.Bundle;
import org.json.JSONObject;import java.util.concurrent.ConcurrentLinkedQueue;
public final class MediaBridge {
 private static final ConcurrentLinkedQueue<String> events=new ConcurrentLinkedQueue<>();
 static final RecordingGate gate=new RecordingGate();
 private static Activity unity;private static boolean registered,recordMode;private static Intent consentIntent;
 public static volatile int state=0;
 private static void lifecycle(Activity a){unity=a;if(registered)return;registered=true;a.getApplication().registerActivityLifecycleCallbacks(new Application.ActivityLifecycleCallbacks(){
  public void onActivityResumed(Activity a){if(a==unity){gate.resume();launchIfReady();}}
  public void onActivityPaused(Activity a){if(a==unity){gate.pause();if(recordMode&&!gate.allowed())stop(a);}}
  public void onActivityCreated(Activity a,Bundle b){}public void onActivityStarted(Activity a){}public void onActivityStopped(Activity a){}public void onActivitySaveInstanceState(Activity a,Bundle b){}public void onActivityDestroyed(Activity a){if(a==unity)stop(a);}
 });}
 public static void record(Activity activity,String directory){if(state!=0)return;state=1;recordMode=true;gate.request();activity.runOnUiThread(()->{try{lifecycle(activity);Intent i=new Intent(activity,CaptureActivity.class);i.putExtra("directory",directory);i.putExtra("mode","record");activity.startActivity(i);}catch(Exception e){error("無法開啟錄影授權");}});}
 static void consent(int code,Intent data,String directory){if(!gate.allowed()){cancelPending();return;}gate.consent();consentIntent=new Intent(unity,RecordingService.class).putExtra("code",code).putExtra("data",data).putExtra("directory",directory);launchIfReady();}
 private static void launchIfReady(){if(consentIntent!=null&&gate.canStart()){Intent i=consentIntent;consentIntent=null;try{unity.startForegroundService(i);}catch(Exception e){error("錄影服務未能啟動");}}}
 static void cancelPending(){gate.cancel();consentIntent=null;state=0;recordMode=false;event("cancel","","","",0,"已取消錄影");}
 public static void pick(Activity activity,String directory){if(state!=0)return;state=1;recordMode=false;activity.runOnUiThread(()->{try{Intent i=new Intent(activity,CaptureActivity.class);i.putExtra("directory",directory);i.putExtra("mode","pick");activity.startActivity(i);}catch(Exception e){error("無法開啟相簿");}});}
 public static void stop(Activity activity){activity.runOnUiThread(()->{if(!recordMode)return;gate.cancel();consentIntent=null;if(state==2){Intent i=new Intent(activity,RecordingService.class).setAction("stop");activity.startService(i);}else cancelPending();});}
 public static int status(){return state;}
 public static String poll(){String s=events.poll();return s==null?"":s;}
 public static void event(String type,String path,String mime,String thumbnail,double seconds,String message){if(type.equals("ready")||type.equals("error")||type.equals("cancel")){gate.cancel();recordMode=false;}try{JSONObject j=new JSONObject();j.put("type",type);j.put("path",path);j.put("mime",mime);j.put("thumbnail",thumbnail);j.put("seconds",seconds);j.put("message",message);events.add(j.toString());}catch(Exception ignored){}}
 static void error(String message){state=0;gate.cancel();consentIntent=null;event("error","","","",0,message);}
}