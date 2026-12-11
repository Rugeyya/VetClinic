namespace VeterinerSistemi.Services;

public class IslemSonucu<T>
{
    public bool Basarili { get; set; }
    public string? HataMesaji { get; set; }
    public T? Veri { get; set; }

    public static IslemSonucu<T> Basari(T veri) => new() { Basarili = true, Veri = veri };
    public static IslemSonucu<T> Hata(string mesaj) => new() { Basarili = false, HataMesaji = mesaj };
}