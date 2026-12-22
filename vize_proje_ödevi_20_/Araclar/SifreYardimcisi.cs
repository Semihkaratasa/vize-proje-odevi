using System.Security.Cryptography;
using System.Text;

namespace vize_proje_ödevi_20_.Araclar
{
    public static class SifreYardimcisi
    {
        public static string HashOlustur(string duzSifre)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(duzSifre));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}