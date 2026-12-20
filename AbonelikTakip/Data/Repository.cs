using System.Collections.Generic;
using System.Linq;
using AbonelikTakip.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AbonelikTakip.Data
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly AppDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public Repository(AppDbContext context)
        {
            _context = context;
            _dbSet = _context.Set<T>();
        }

        public List<T> TumunuGetir()
        {
            return _dbSet.ToList();
        }

        public T? IdIleGetir(int id)
        {
            return _dbSet.Find(id);
        }

        public void Ekle(T varlik)
        {
            _dbSet.Add(varlik);
            _context.SaveChanges();
        }

        public void Guncelle(T varlik)
        {
            _dbSet.Update(varlik);
            _context.SaveChanges();
        }

        public void Sil(int id)
        {
            T? kayit = _dbSet.Find(id);
            if (kayit != null)
            {
                _dbSet.Remove(kayit);
                _context.SaveChanges();
            }
        }
    }
}
