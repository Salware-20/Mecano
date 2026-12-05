using Mecano.Logica.Utilidades;

namespace Mecano.Tests.Unit;

public class PasswordHasherTests
{
    private const string Password = "ClaveSegura123*";

    [Fact]
    public void Hash_usa_el_formato_salt_y_hash_en_base64()
    {
        var hash = PasswordHasher.Hash(Password);
        var partes = hash.Split('$');

        Assert.Equal(2, partes.Length);
        Assert.Equal(16, Convert.FromBase64String(partes[0]).Length);
        Assert.Equal(32, Convert.FromBase64String(partes[1]).Length);
    }

    [Fact]
    public void Hash_genera_un_salt_distinto_para_la_misma_contrasena()
    {
        var primero = PasswordHasher.Hash(Password);
        var segundo = PasswordHasher.Hash(Password);

        Assert.NotEqual(primero, segundo);
        Assert.True(PasswordHasher.Verify(Password, primero));
        Assert.True(PasswordHasher.Verify(Password, segundo));
    }

    [Fact]
    public void Verify_acepta_la_contrasena_correcta_y_rechaza_la_incorrecta()
    {
        var hash = PasswordHasher.Hash(Password);

        Assert.True(PasswordHasher.Verify(Password, hash));
        Assert.False(PasswordHasher.Verify("OtraClave123*", hash));
    }

    [Fact]
    public void Verify_rechaza_un_hash_en_texto_plano_legado()
    {
        Assert.False(PasswordHasher.Verify(Password, Password));
    }

    [Theory]
    [InlineData("")]
    [InlineData("$")]
    [InlineData("no-es-base64$tampoco")]
    [InlineData("una$parte$extra")]
    [InlineData("$$")]
    public void Verify_devuelve_false_ante_un_hash_malformado(string hash)
    {
        Assert.False(PasswordHasher.Verify(Password, hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Hash_rechaza_contrasenas_vacias(string? password)
    {
        Assert.ThrowsAny<ArgumentException>(() => PasswordHasher.Hash(password!));
    }
}
