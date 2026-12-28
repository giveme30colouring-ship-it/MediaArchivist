package com.mediaarchivist.companion;
import java.net.URI;
import java.util.Locale;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
final class ConnectionPolicy {
    private static final Pattern ORIGIN=Pattern.compile("^(https?)://([A-Za-z0-9.-]+)(?::([1-9][0-9]{0,4}))?/?$",Pattern.CASE_INSENSITIVE);
    static final class Result {final String origin;final boolean unencrypted;Result(String o,boolean u){origin=o;unencrypted=u;}}
    private ConnectionPolicy() {}
    static Result parse(String raw){
        if(raw==null||raw.length()>253||!raw.equals(raw.trim()))return null;
        for(int i=0;i<raw.length();i++){char c=raw.charAt(i);if(c<=32||c>=127||c=='%'||c=='\\')return null;}
        Matcher m=ORIGIN.matcher(raw);if(!m.matches())return null;
        String protocol=m.group(1).toLowerCase(Locale.ROOT),host=m.group(2).toLowerCase(Locale.ROOT),portText=m.group(3);
        String[] labels=host.split("\\.",-1);if(host.length()>253)return null;
        for(String label:labels){if(label.length()<1||label.length()>63||!label.matches("[a-z0-9](?:[a-z0-9-]*[a-z0-9])?"))return null;}
        // Prevent browser numeric host reinterpretation, including hexadecimal and shortened notation.
        boolean numeric=true;for(String label:labels)if(!label.matches("[0-9]+"))numeric=false;
        int[] ip=new int[4];
        if(numeric){
            if(labels.length!=4)return null;
            for(int i=0;i<4;i++){try{ip[i]=Integer.parseInt(labels[i]);if(ip[i]>255||!Integer.toString(ip[i]).equals(labels[i]))return null;}catch(Exception bad){return null;}}
        }else if(labels[labels.length-1].matches("(?i)(?:[0-9]+|0x[0-9a-f]+)"))return null;
        int port=-1;if(portText!=null){try{port=Integer.parseInt(portText);if(port>65535)return null;}catch(Exception bad){return null;}}
        boolean privateIp=numeric&&(ip[0]==10||ip[0]==192&&ip[1]==168||ip[0]==172&&ip[1]>=16&&ip[1]<=31);
        if("http".equals(protocol)&&!privateIp)return null;
        if(("https".equals(protocol)&&port==443)||("http".equals(protocol)&&port==80))port=-1;
        try{URI uri=new URI(protocol,null,host,port,"/",null,null);if(uri.getHost()==null||!host.equals(uri.getHost()))return null;return new Result(uri.toASCIIString(),"http".equals(protocol));}
        catch(Exception bad){return null;}
    }
}
