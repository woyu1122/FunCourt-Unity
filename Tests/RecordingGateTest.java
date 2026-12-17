package tw.funcourt.media;
public class RecordingGateTest {
 static void check(boolean b,String text){if(!b)throw new AssertionError(text);System.out.println("PASS "+text);}
 public static void main(String[] args){
  RecordingGate g=new RecordingGate();g.request();g.pause();check(g.allowed(),"permission overlay may pause Unity");g.consent();check(!g.canStart(),"never start while Unity backgrounded");g.resume();check(g.start(),"start after consent and Unity resume");g.pause();check(!g.allowed(),"Home cancels before Unity event polling");
  g.request();g.pause();g.cancel();g.consent();g.resume();check(!g.start(),"AR exit during pending consent prevents start");
  g.request();g.cancel();g.resume();check(!g.canStart(),"consent cancellation stays cancelled");
  g.request();g.pause();g.consent();g.resume();g.pause();check(!g.start(),"Home between resume and service start cancels");
 }
}
