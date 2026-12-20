using System.Collections.Generic;

namespace AbonelikTakip.Interfaces
{
    public interface IRepository<T> where T : class
    {
        List<T> TumunuGetir();
        T? IdIleGetir(int id);
        void Ekle(T varlik);
        void Guncelle(T varlik);
        void Sil(int id);
    }
}
