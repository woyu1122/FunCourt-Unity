package tw.funcourt.media;
// Shared by Activity lifecycle and Service: Unity polling never controls safety.
public final class RecordingGate {
 private boolean permitted,foreground,consented,started;
 public synchronized void request(){permitted=true;foreground=true;consented=false;started=false;}
 public synchronized void consent(){consented=true;}
 public synchronized void pause(){foreground=false;if(consented||started)cancel();}
 public synchronized void resume(){foreground=true;}
 public synchronized void cancel(){permitted=false;consented=false;started=false;}
 public synchronized boolean allowed(){return permitted;}
 public synchronized boolean canStart(){return permitted&&foreground&&consented&&!started;}
 public synchronized boolean start(){if(!canStart())return false;started=true;return true;}
}
