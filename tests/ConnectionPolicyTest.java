package com.mediaarchivist.companion;
public final class ConnectionPolicyTest {
 public static void main(String[] a){int n=0;
 String[][] valid={{"https://example.invalid","https://example.invalid/","false"},{"HTTPS://Example.INVALID:443/","https://example.invalid/","false"},{"https://media.example.invalid:8443","https://media.example.invalid:8443/","false"},{"https://10.1.2.3:8097","https://10.1.2.3:8097/","false"},{"http://10.0.0.1","http://10.0.0.1/","true"},{"http://172.16.1.2:8000","http://172.16.1.2:8000/","true"},{"http://172.31.0.1","http://172.31.0.1/","true"},{"http://192.168.1.2","http://192.168.1.2/","true"},{"https://127.0.0.1","https://127.0.0.1/","false"}};
 for(String[] v:valid){ConnectionPolicy.Result r=ConnectionPolicy.parse(v[0]);if(r==null||!r.origin.equals(v[1])||r.unencrypted!=Boolean.parseBoolean(v[2]))throw new AssertionError(v[0]);n++;}
 String[] invalid={null,""," https://example.invalid","https://example.invalid ","https://a.invalid/a","https://a.invalid/?token=x","https://a.invalid/#a","https://user:pass@a.invalid","https://a.invalid:0","https://a.invalid:65536","https://a.invalid:0443","https://a..invalid","https://a.invalid.","https://a-invalid-.invalid","https://[::1]","https://127.1","https://0x7f000001","https://0177.0.0.1","https://256.0.0.1","https://a%2einvalid","https://a.invalid\\@evil.invalid","file:///tmp/x","javascript:alert(1)","http://example.invalid","http://127.0.0.1","http://172.15.0.1","http://172.32.0.1","http://192.169.0.1","https://é.invalid","https://a.invalid\n"};
 for(String v:invalid){if(ConnectionPolicy.parse(v)!=null)throw new AssertionError(v);n++;}
 System.out.println(n+" connection policy cases passed");
 }
}
