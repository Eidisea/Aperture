using System.Security.Cryptography;
using Aperture.Infrastructure.Security;

// Phase 8.0: SecretProtector keeps a secret readable only with the same key, and refuses an altered value.
var fails = 0;
void Check(string name, bool ok, string detail = "") { if (!ok) fails++; Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}{(detail.Length > 0 ? "  -- " + detail : "")}"); }
bool Throws(Action a) { try { a(); return false; } catch (CryptographicException) { return true; } }

var key = RandomNumberGenerator.GetBytes(32);
var p = SecretProtector.FromBase64(Convert.ToBase64String(key))!;
const string secret = "1//0g-refresh-token-example ñ 🙂";
var c1 = p.Protect(secret);
var c2 = p.Protect(secret);
Check("round trip gives the same text back", p.Unprotect(c1) == secret);
Check("the stored value starts with v1: and doesn't contain the secret", c1.StartsWith("v1:") && !c1.Contains("refresh"), c1[..12] + "...");
Check("the same secret twice gives two different values (fresh nonce)", c1 != c2);
var bytes = Convert.FromBase64String(c1[3..]); bytes[^1] ^= 1;
Check("an altered value is refused", Throws(() => p.Unprotect("v1:" + Convert.ToBase64String(bytes))));
var other = new SecretProtector(RandomNumberGenerator.GetBytes(32));
Check("another key can't read it", Throws(() => other.Unprotect(c1)));
Check("a plain value is refused", Throws(() => p.Unprotect("not-protected")));
Check("a missing key gives no protector", SecretProtector.FromBase64(null) == null && SecretProtector.FromBase64("  ") == null);
Check("a key that isn't 32 bytes gives no protector", SecretProtector.FromBase64(Convert.ToBase64String(new byte[16])) == null && SecretProtector.FromBase64("not base64!") == null);
Console.WriteLine(fails == 0 ? "ALL PASSED" : $"{fails} FAILED");
return fails == 0 ? 0 : 1;
