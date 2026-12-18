using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Ec.Edu.Monster.G07.Logingr07.Utils;

/// <summary>Hash SHA-256, política de contraseñas, tokens, IP del cliente y limpieza de textos.</summary>
public static class SeguridadUtil
{
    /// <summary>Hash SHA-256 (64 caracteres hexadecimales en minúsculas) del texto recibido.</summary>
    public static string Sha256(string texto) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));

    /// <summary>Compara dos hashes en tiempo constante para no filtrar información por tiempos.</summary>
    public static bool Coincide(string? passwordPlano, string? hashGuardado) =>
        passwordPlano != null && hashGuardado != null && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(Sha256(passwordPlano)),
            Encoding.UTF8.GetBytes(hashGuardado.ToLowerInvariant()));

    /// <summary>
    /// Política del hospital: mínimo 8 caracteres, al menos una letra y al menos un número.
    /// Devuelve null si cumple o el mensaje del error.
    /// </summary>
    public static string? ValidarPolitica(string? password)
    {
        if (password == null || password.Length < 8)
        {
            return "La contraseña debe tener al menos 8 caracteres.";
        }
        if (password.Length > 64)
        {
            return "La contraseña no puede superar 64 caracteres.";
        }
        if (!Regex.IsMatch(password, "[A-Za-zÁÉÍÓÚáéíóúÑñ]"))
        {
            return "La contraseña debe incluir al menos una letra.";
        }
        return Regex.IsMatch(password, "[0-9]") ? null : "La contraseña debe incluir al menos un número.";
    }

    /// <summary>Token aleatorio de 64 caracteres hexadecimales (256 bits).</summary>
    public static string GenerarToken() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    public static string? IpCliente(HttpContext contexto)
    {
        var ip = contexto.Connection.RemoteIpAddress;
        if (ip == null)
        {
            return null;
        }
        return IPAddress.IsLoopback(ip) ? "127.0.0.1" : (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString();
    }

    /// <summary>Texto sin espacios a los lados; nunca null.</summary>
    public static string Texto(string? valor) => valor?.Trim() ?? "";

    /// <summary>Igual que Texto, y además deja un solo espacio entre palabras.</summary>
    public static string TextoSimple(string? valor) => Regex.Replace(Texto(valor), @"\s+", " ");
}
