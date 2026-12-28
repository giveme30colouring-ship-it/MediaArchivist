package com.mediaarchivist.companion;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.Intent;
import android.content.ActivityNotFoundException;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Bundle;
import android.text.InputType;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.ImageView;
import android.widget.ScrollView;
import android.widget.TextView;

public final class MainActivity extends Activity {
    private static final int BG=0xfff3f5fc, INK=0xff14203d, MUTED=0xff49556e, ACTION=0xff087965, NAVY=0xff172432, WHITE=0xffffffff;
    private final int[] poses={R.drawable.archivist,R.drawable.archivist_busy,R.drawable.archivist_happy,R.drawable.archivist_relaxed,R.drawable.archivist_searching,R.drawable.archivist_warning};
    private final String[] poseNames={"Original","Busy","Happy","Relaxed","Searching","Warning"};
    private int shownPose=0;
    @Override public void onCreate(Bundle saved){
        super.onCreate(saved);
        ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);scroll.setBackgroundColor(BG);
        LinearLayout root=vertical();root.setPadding(dp(16),dp(20),dp(16),dp(20));scroll.addView(root,new ScrollView.LayoutParams(-1,-2));
        scroll.setOnApplyWindowInsetsListener((v,insets)->{scroll.setPadding(insets.getSystemWindowInsetLeft(),insets.getSystemWindowInsetTop(),insets.getSystemWindowInsetRight(),insets.getSystemWindowInsetBottom());return insets;});
        setContentView(scroll);scroll.requestApplyInsets();
        LinearLayout hero=card(NAVY);ImageView logo=new ImageView(this);logo.setImageResource(R.drawable.app_icon);logo.setContentDescription("Original Media Archivist logo");logo.setScaleType(ImageView.ScaleType.FIT_CENTER);hero.addView(logo,new LinearLayout.LayoutParams(dp(72),dp(72)));
        tile(hero,"ANDROID COMPANION · DEVELOPER BETA",13,0xff9ce8d5,true);
        tile(hero,"Media Archivist",30,WHITE,true);
        tile(hero,"Open the dashboard you already run, on your phone.",17,0xffe8f0f6,false);
        ImageView mascot=new ImageView(this);mascot.setImageResource(poses[0]);mascot.setContentDescription("Original Archivist mascot");mascot.setScaleType(ImageView.ScaleType.FIT_CENTER);hero.addView(mascot,new LinearLayout.LayoutParams(dp(96),dp(96)));
        TextView pose=text("Original mascot",14,WHITE,false);hero.addView(pose);
        Button next=action("Show next original character pose");next.setOnClickListener(v->{shownPose=(shownPose+1)%poses.length;mascot.setImageResource(poses[shownPose]);mascot.setContentDescription(poseNames[shownPose]+" mascot");pose.setText(poseNames[shownPose]+" mascot");});hero.addView(next);
        root.addView(hero);gap(root,16);
        LinearLayout setup=card(WHITE);tile(setup,"Connect to your own server",23,INK,true);
        tile(setup,"Enter the address of the dashboard you control or trust. The companion does not include a media database or create an account.",16,MUTED,false);
        EditText address=new EditText(this);address.setHint("https://your-server.example");address.setContentDescription("Trusted dashboard origin");address.setSingleLine(true);address.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_VARIATION_URI);address.setTextSize(16);address.setSaveEnabled(false);address.setId(View.NO_ID);if(android.os.Build.VERSION.SDK_INT>=26)address.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);setup.addView(address,new LinearLayout.LayoutParams(-1,-2));
        Button review=action("Review connection");review.setOnClickListener(v->{ConnectionPolicy.Result result=ConnectionPolicy.parse(address.getText().toString());if(result==null){address.setError("Enter a valid HTTPS origin only, or explicit private IPv4 HTTP on trusted home Wi-Fi.");return;}
            String text=result.unencrypted?"HTTP is not encrypted. Continue only on your own trusted Wi-Fi. Do not enter sensitive or reused passwords.":"Your browser will verify the HTTPS certificate. Continue only if you control or trust the server.";
            new AlertDialog.Builder(this).setTitle("Open this exact address?").setMessage(result.origin+"\n\n"+text).setNegativeButton("Cancel",null).setPositiveButton("Open browser",(d,i)->{ConnectionPolicy.Result fresh=ConnectionPolicy.parse(address.getText().toString());if(fresh!=null&&fresh.origin.equals(result.origin)){open(fresh.origin);address.setText("");}}).show();
        });setup.addView(review);root.addView(setup);gap(root,16);
        LinearLayout info=card(WHITE);tile(info,"Privacy and connection",22,INK,true);
        tile(info,"The dashboard opens in your chosen browser. The companion has no internet permission, no WebView, no saved server address, no password storage, no account, telemetry or analytics. Your browser manages sign-in and history.\n\nPrefer HTTPS. Do not expose or port-forward your home server.",15,MUTED,false);root.addView(info);gap(root,18);
        TextView end=text("Media Archivist companion · 0.1.1 · Developer beta",12,MUTED,false);end.setGravity(Gravity.CENTER);root.addView(end);
    }
    private void open(String origin){
        ConnectionPolicy.Result result=ConnectionPolicy.parse(origin);if(result==null||!result.origin.equals(origin))return;
        Intent intent=new Intent(Intent.ACTION_VIEW,Uri.parse(origin));intent.addCategory(Intent.CATEGORY_BROWSABLE);
        try{startActivity(Intent.createChooser(intent,"Choose your web browser"));}
        catch(ActivityNotFoundException ex){new AlertDialog.Builder(this).setTitle("Browser unavailable").setMessage("A web browser is needed to view your dashboard.").setPositiveButton("OK",null).show();}
    }
    private int dp(float n){return (int)(n*getResources().getDisplayMetrics().density+0.5f);}
    private LinearLayout vertical(){LinearLayout l=new LinearLayout(this);l.setOrientation(LinearLayout.VERTICAL);return l;}
    private GradientDrawable shape(int color,int radius){GradientDrawable d=new GradientDrawable();d.setColor(color);d.setCornerRadius(dp(radius));return d;}
    private LinearLayout card(int color){LinearLayout l=vertical();l.setPadding(dp(20),dp(18),dp(20),dp(18));l.setBackground(shape(color,20));return l;}
    private TextView text(String s,int sp,int color,boolean bold){TextView t=new TextView(this);t.setText(s);t.setTextSize(sp);t.setTextColor(color);if(bold)t.setTypeface(Typeface.DEFAULT,Typeface.BOLD);t.setLineSpacing(dp(3),1);return t;}
    private void tile(LinearLayout l,String s,int sp,int color,boolean bold){TextView t=text(s,sp,color,bold);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.topMargin=dp(8);p.bottomMargin=dp(8);l.addView(t,p);}
    private Button action(String s){Button b=new Button(this);b.setText(s);b.setAllCaps(false);b.setTextSize(16);b.setTextColor(WHITE);b.setBackground(shape(ACTION,12));b.setMinHeight(dp(52));b.setPadding(dp(12),dp(10),dp(12),dp(10));LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.topMargin=dp(12);b.setLayoutParams(p);return b;}
    private void gap(LinearLayout l,int height){View v=new View(this);l.addView(v,new LinearLayout.LayoutParams(-1,dp(height)));}
}
