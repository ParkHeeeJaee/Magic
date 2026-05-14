using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using System;

public static class TokenManager
{
    private static readonly string filePath = Application.persistentDataPath + "/tokens.dat";
    // AES-128을 위해 key와 iv 모두 16바이트(16 ASCII characters)로 설정해야 합니다.
    // ❗️보안 경고: 이 키는 예시이며, 실제 프로덕션에서는 절대 하드코딩하지 마세요.
    private static readonly byte[] key = Encoding.UTF8.GetBytes("a1b2c3d4e5f6g7h8"); // 16바이트
    private static readonly byte[] iv = Encoding.UTF8.GetBytes("h8g7f6e5d4c3b2a1");   // 16바이트

    // access token과 refresh token을 함께 저장
    public static void SaveTokens(string accessToken, string refreshToken)
    {
        try
        {
            string combinedTokens = $"{accessToken}|{refreshToken}";
            // 암호화 로직을 임시로 비활성화하고 평문으로 저장합니다.
            // byte[] encryptedData = Encrypt(combinedTokens);
            // File.WriteAllBytes(filePath, encryptedData);
            File.WriteAllText(filePath, combinedTokens, Encoding.UTF8);

            Debug.Log("토큰 저장 성공! (암호화 비활성화됨)");
        }
        catch (Exception ex)
        {
            Debug.LogError("토큰 저장 실패: " + ex.Message);
        }
    }

    // 저장된 두 토큰을 불러옴 (튜플 반환)
    public static (string accessToken, string refreshToken) LoadTokens()
    {
        if (File.Exists(filePath))
        {
            try
            {
                // 복호화 로직을 임시로 비활성화하고 평문으로 읽어옵니다.
                // byte[] encryptedData = File.ReadAllBytes(filePath);
                // string decryptedData = Decrypt(encryptedData);
                string decryptedData = File.ReadAllText(filePath, Encoding.UTF8);

                string[] tokens = decryptedData.Split('|');

                if (tokens.Length == 2)
                {
                    return (tokens[0], tokens[1]);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("토큰 불러오기 실패: " + ex.Message);
            }
        }
        return (null, null);
    }
    
    // 이 메서드는 기존 코드와 동일합니다.
    private static byte[] Encrypt(string data)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = key;
            aes.IV = iv;
            using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
            using (var ms = new MemoryStream())
            using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
            using (var sw = new StreamWriter(cs))
            {
                sw.Write(data);
                sw.Flush();
                return ms.ToArray();
            }
        }
    }

    // 이 메서드는 기존 코드와 동일합니다.
    private static string Decrypt(byte[] data)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = key;
            aes.IV = iv;
            using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
            using (var ms = new MemoryStream(data))
            using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
            using (var sr = new StreamReader(cs))
            {
                return sr.ReadToEnd();
            }
        }
    }
}