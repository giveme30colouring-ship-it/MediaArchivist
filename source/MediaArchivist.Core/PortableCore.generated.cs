// Exact candidate declarations and hash methods; only containing class and visibility changed.
using System.Security.Cryptography;
public record Media(string Id,string Name,string Detail,DateTime Date,string Poster,string Link,string Kind, DateTime Released=default, bool Played=false, bool Favorite=false, string Imdb="", string Overview="", string Quality="", double Rating=0, string Runtime="", string QualityIdentity="", string SeriesId="",long PositionTicks=0,long DurationTicks=0,double Progress=-1);
public record QualitySnapshot(string Quality, string ItemId); public record QualityEvent(Media Item,string Before,string After,DateTime Detected); public class QualityHistory { public Dictionary<string,QualitySnapshot> Baseline {get;set;}=new(); public List<QualityEvent> Events {get;set;}=new(); }
public static class WebAuth {
public static string HashWebPassword(string password){var salt=RandomNumberGenerator.GetBytes(32);var hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,600000,HashAlgorithmName.SHA256,32);return Convert.ToBase64String(salt)+":"+Convert.ToBase64String(hash);}
public static bool VerifyWebPassword(string password,string stored){try{var parts=stored.Split(':');if(parts.Length!=2||password.Length>256)return false;var salt=Convert.FromBase64String(parts[0]);var expected=Convert.FromBase64String(parts[1]);var actual=Rfc2898DeriveBytes.Pbkdf2(password,salt,600000,HashAlgorithmName.SHA256,32);return CryptographicOperations.FixedTimeEquals(expected,actual);}catch{return false;}}
}
