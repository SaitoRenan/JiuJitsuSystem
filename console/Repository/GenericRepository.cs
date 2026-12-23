using System.Text;

namespace ProvaCampJiu.GenericRepository;

public class GenericRepository<T>
    {
        private readonly List<T> _items = new List<T>();
        public void Add(T item) => _items.Add(item);
        public List<T> GetAll() => new List<T>(_items);
    }
  
  