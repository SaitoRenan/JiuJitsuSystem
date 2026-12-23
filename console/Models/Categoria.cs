using System.ComponentModel.DataAnnotations.Schema;
using System;
using ProvaCampJiu.Models;

namespace ProvaCampJiu.Models;

public class Categoria
{
    public int IdCategoria { get; set; }
    public string Nome { get; set; }
    public double PesoMax { get; set; }
    public double PesoMin { get; set; }

    public Categoria()
    {
    }

    public Categoria(int idCategoria, string nome, double pesoMax, double pesoMin)
    {
        IdCategoria = idCategoria;
        Nome = nome;
        PesoMax = pesoMax;
        PesoMin = pesoMin;
    }

    public override string ToString()
    {
        return $"Id: {IdCategoria}, Nome: {Nome}, " +
               $"Peso mínimo: {PesoMin}, Peso máximo: {PesoMax}";
    }
}