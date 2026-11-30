/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: CheckCodeHandle.cs
    File description: CheckCodeHandle related implementation

    Created by: Senparc - 20200724

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.31.1-preview12 Improved core module metadata, localization support, and source comments

    Modified by: Senparc - 20261127
    Change description: v0.31.1.2-preview13 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Senparc.CO2NET.Cache;
using System;
using System.Collections.Generic;

namespace Senparc.Ncf.Core.Utility
{
    /// <summary>Identifies the business flow that owns a verification code.</summary>
    public enum CheckCodeKind
    {
        /// <summary>Registration verification.</summary>
        Reg = 0,
        /// <summary>Login verification.</summary>
        Login = 1,
        /// <summary>SMS verification.</summary>
        SMS = 2
    }

    public class CheckCodeHandle
    {
        private CheckCodeKind _checkCodeKind;
        private const string COOKIE_NAME_PREFIX = "senparccheckcodeverify_";
        private string _cookieName;
        private HttpContext _httpContext;
        private IMemoryCache _cache;
        private string _checkCodeSalt = "_senparccheckcode";
        private Dictionary<string, string> checkedCodeCollection
        {
            get
            {
                var cacheStrategy = CacheStrategyFactory.GetObjectCacheStrategyInstance();
                if (cacheStrategy.Get("SenparcCheckCodeSuccessCollection") == null)
                {
                    cacheStrategy.Set("SenparcCheckCodeSuccessCollection", new Dictionary<string, string>(), TimeSpan.FromMinutes(20));
                }
                return _cache.Get<Dictionary<string, string>>("SenparcCheckCodeSuccessCollection");
            }
        }

        /// <summary>
        /// Initializes check-code generation and validation for one request context.
        /// </summary>
        /// <param name="checkCodeKind">The kind of verification code.</param>
        /// <param name="httpContext">The HTTP context used for cookies.</param>
        public CheckCodeHandle(CheckCodeKind checkCodeKind, HttpContext httpContext)
        {
            _checkCodeKind = checkCodeKind;
            _cookieName = COOKIE_NAME_PREFIX + (int)checkCodeKind;
            _httpContext = httpContext;

        }

        /// <summary>
        /// Generates a four-character verification code and stores its signed value in a cookie.
        /// </summary>
        /// <returns>The generated verification code.</returns>
        public string GenerateCheckCode()
        {
            //int number;
            char code;
            string checkcode = string.Empty;
            System.Random random = new Random();

            //string[] str = new string[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z", "a", "b", "c", "d", "e", "f", "g", "h", "i", "j", "k", "l", "m", "n", "o", "p", "q", "r", "s", "t", "u", "v", "w", "x", "y", "z" };
            string str1 = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";//abcdefghijklmnopqrstuvwxyz

            for (int i = 0; i < 4; i++)
            {

                //code = (char)str[random.Next(0, 61)];
                code = str1[random.Next(0, str1.Length - 1)];

                checkcode += code.ToString();

                //number = random.Next();
                //if (number % 2 == 0
                //    code = (char)('0' + (char)(number % 10));
                //else
                //    code = (char)('0' + (char)(number % 10));
                //checkcode += code.ToString();
            }

            this.SaveToCookie(checkcode);

            //base.Response.Write("<script>alert('sdfdssf');</script>" + checkcode.ToString());
            //Response.Cookies.Add(new HttpCookie("checkcode", checkcode));
            return checkcode;
        }

        /// <summary>
        /// Stores a signed verification code in the request's check-code cookie for one day.
        /// </summary>
        /// <param name="checkCode">The plain verification code to protect.</param>
        public void SaveToCookie(string checkCode)
        {
            DateTimeOffset to = new DateTimeOffset(DateTime.Now.AddDays(1));
            var verifyCode = GenerateVerifyCode(checkCode, null);
            var value = $"checkcode={verifyCode}";
            _httpContext.Response.Cookies.Append(this._cookieName, value, new CookieOptions() { Expires = to });
        }

        /// <summary>
        /// Validates a submitted code against the signed cookie and prevents reuse.
        /// </summary>
        /// <param name="inputCheckCode">The code submitted by the client.</param>
        /// <returns><see langword="true"/> when the code is valid and has not been consumed.</returns>
        public bool ValidateCheckCode(string inputCheckCode)
        {
            if (string.IsNullOrEmpty(inputCheckCode))
            {
                return false;
            }

            var myCookie = _httpContext.Request.Cookies[this._cookieName];

            if (myCookie == null || !myCookie.StartsWith("checkcode="))
            {
                return false;
            }

            string checkCodeVerify = myCookie.Split('=')[1];
            if (string.IsNullOrEmpty(checkCodeVerify) || checkCodeVerify.Length < 32)
            {
                return false;
            }
            if (checkedCodeCollection.ContainsKey(checkCodeVerify))
            {
                return false;
            }
            var verifyCode = GenerateVerifyCode(inputCheckCode.Trim(), checkCodeVerify.Substring(checkCodeVerify.Length - 32, 32));
            if (verifyCode.ToUpper() != checkCodeVerify.ToUpper())
            {
                return false;
            }
            checkedCodeCollection.Add(checkCodeVerify, inputCheckCode);
            return true;

            //Legacy comment translated to English.
        }

        /// <summary>
        /// Produces the verification token combining code kind, MD5 digest, and salt/key material.
        /// </summary>
        /// <param name="inputCheckCode">The plain check code.</param>
        /// <param name="key">The optional key; blank values receive a generated key.</param>
        /// <returns>The serialized verification token.</returns>
        public string GenerateVerifyCode(string inputCheckCode, string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                key = Guid.NewGuid().ToString().Replace("-", "");
            }
            string verifyFormat = "{0}{1}{2}";
            string checkcodeEncoding = MD5.GetMD5Code(inputCheckCode.ToUpper(), key.ToUpper() + _checkCodeSalt).Replace("-", "");
            string verifyCode = string.Format(verifyFormat,
                                    ((int)_checkCodeKind).ToString(),
                                    checkcodeEncoding,
                                    key
                                    );
            return verifyCode;
        }
    }
}
