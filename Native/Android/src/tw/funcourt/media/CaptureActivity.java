package tw.funcourt.media;
import android.app.*;import android.os.*;import android.content.*;import android.media.*;import android.media.projection.*;import android.graphics.*;import android.net.Uri;
import java.io.*;import java.util.UUID;
public class CaptureActivity extends Activity {
 private String directory,mode;
 public void onCreate(Bundle b){super.onCreate(b);directory=getIntent().getStringExtra("directory");mode=getIntent().getStringExtra("mode");if(b!=null)return;
  try{if("record".equals(mode)){MediaProjectionManager m=(MediaProjectionManager)getSystemService(MEDIA_PROJECTION_SERVICE);Intent i=m.createScreenCaptureIntent();startActivityForResult(i,101);}else{Intent i=new Intent(Intent.ACTION_OPEN_DOCUMENT);i.setType("*/*");i.putExtra(Intent.EXTRA_MIME_TYPES,new String[]{"image/jpeg","image/png","video/mp4"});i.addCategory(Intent.CATEGORY_OPENABLE);startActivityForResult(i,102);}}catch(Exception e){MediaBridge.error("無法啟動媒體選擇");finish();}}
 protected void onActivityResult(int request,int result,Intent data){super.onActivityResult(request,result,data);if(result!=RESULT_OK||data==null){MediaBridge.state=0;MediaBridge.event("cancel","","","",0,"已取消");finish();return;}
  if(request==101){MediaBridge.consent(result,data,directory);finish();}
  else if(request==102){Uri uri=data.getData();new Thread(()->{importFile(uri);runOnUiThread(()->finish());}).start();}}
 protected void onStop(){super.onStop();if("record".equals(mode)&&!isFinishing()&&!isChangingConfigurations())MediaBridge.cancelPending();}
 private void importFile(Uri uri){File file=null;try{new File(directory).mkdirs();String mime=getContentResolver().getType(uri);boolean video="video/mp4".equals(mime);if(!video&&!"image/jpeg".equals(mime)&&!"image/png".equals(mime))throw new IOException("請選擇 JPG、PNG 或 MP4");
   file=new File(directory,UUID.randomUUID().toString()+(video?".mp4":".jpg"));String thumb=file.getAbsolutePath()+".thumb.jpg";double seconds=0;
   if(video){try(InputStream in=getContentResolver().openInputStream(uri);OutputStream out=new FileOutputStream(file)){byte[] buffer=new byte[65536];int n;long total=0;while((n=in.read(buffer))!=-1){total+=n;if(total>10*1024*1024)throw new IOException("影片須小於 10 MB");out.write(buffer,0,n);}}
    MediaMetadataRetriever r=new MediaMetadataRetriever();try{r.setDataSource(file.getAbsolutePath());seconds=Double.parseDouble(r.extractMetadata(MediaMetadataRetriever.METADATA_KEY_DURATION))/1000;if(seconds<=0||seconds>20.5)throw new IOException("請選擇 20 秒以內的影片");Bitmap bitmap=r.getFrameAtTime(0);if(bitmap!=null){try(OutputStream out=new FileOutputStream(thumb)){bitmap.compress(Bitmap.CompressFormat.JPEG,78,out);}bitmap.recycle();}}finally{r.release();}}
   else{BitmapFactory.Options options=new BitmapFactory.Options();options.inJustDecodeBounds=true;try(InputStream in=getContentResolver().openInputStream(uri)){BitmapFactory.decodeStream(in,null,options);}if(options.outWidth<=0||options.outHeight<=0)throw new IOException("相片無法讀取");int max=Math.max(options.outWidth,options.outHeight);options.inSampleSize=1;while(max/options.inSampleSize>1600)options.inSampleSize*=2;options.inJustDecodeBounds=false;Bitmap bitmap;try(InputStream in=getContentResolver().openInputStream(uri)){bitmap=BitmapFactory.decodeStream(in,null,options);}if(bitmap==null)throw new IOException("相片無法讀取");
    int orientation=1;try(InputStream in=getContentResolver().openInputStream(uri)){orientation=new ExifInterface(in).getAttributeInt(ExifInterface.TAG_ORIENTATION,1);}catch(Exception ignored){}
    Matrix matrix=new Matrix();switch(orientation){case 2:matrix.setScale(-1,1);break;case 3:matrix.setRotate(180);break;case 4:matrix.setRotate(180);matrix.postScale(-1,1);break;case 5:matrix.setRotate(90);matrix.postScale(-1,1);break;case 6:matrix.setRotate(90);break;case 7:matrix.setRotate(-90);matrix.postScale(-1,1);break;case 8:matrix.setRotate(-90);break;}
    if(orientation>1&&orientation<=8){Bitmap rotated=Bitmap.createBitmap(bitmap,0,0,bitmap.getWidth(),bitmap.getHeight(),matrix,true);if(rotated!=bitmap){bitmap.recycle();bitmap=rotated;}}
try(OutputStream out=new FileOutputStream(file)){bitmap.compress(Bitmap.CompressFormat.JPEG,88,out);}bitmap.recycle();mime="image/jpeg";thumb=file.getAbsolutePath();}
   MediaBridge.state=0;MediaBridge.event("ready",file.getAbsolutePath(),mime,thumb,seconds,"");
  }catch(Exception e){if(file!=null)file.delete();MediaBridge.error(e.getMessage()==null?"媒體讀取失敗":e.getMessage());}}
}
