using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace aznews.Utilities
{
    public class Functions

    {

        public static int _UserID = 0;
        public static string _UserName = string.Empty;
        public static string _Email = string.Empty;
        public static string _Message = string.Empty;
        public static string TitleSlugGeneration(string type, string? title, long id)
{
    return type + "-" + SlugGenerator.SlugGenerator.GenerateSlug(title) + "-" + id.ToString() + ".html";
}


public static string getCurrentDate()
{
    //Lấy ngày tháng năm hiện tại, định dạng theo dạng DateTime
    //trong bảng tblPost lưu tại cơ sở dữ liệu aznews trong SQL Server
    return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
}


public static string MD5Hash(string text)
        {
            MD5 md5 = new MD5CryptoServiceProvider();
            md5.ComputeHash(ASCIIEncoding.ASCII.GetBytes(text));
            byte[] result = md5.Hash;
            StringBuilder strBuilder = new StringBuilder();
#pragma warning disable CS8602 // Dereference of a possibly null reference.
            for (int i = 0; i < result.Length; i++)
                strBuilder.Append(result[i].ToString("x2"));
#pragma warning restore CS8602 // Dereference of a possibly null reference.
            return strBuilder.ToString();
        }

        public static string MD5Password(string text)
        {
            string str = MD5Hash(text);
            for (int i = 0; i <= 5; i++)
                str = MD5Hash(str + str);
            return str;
        }
        public static bool IsLogin()
{
    if ((Functions._UserID <= 0) || string.IsNullOrEmpty(Functions._UserName) || string.IsNullOrEmpty(Functions._Email))
        return false;
    return true;
}
    }
}
