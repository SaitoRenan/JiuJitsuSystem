namespace ProvaCampJiu.Models;

public class Academia 
{
    public int IdAcademia { get; set; }
    public string NomeAcademia { get; set; }
    public string ProfessorNome  { get; set; }

    public Academia(int idAcademia, string nomeAcademia, string professorNome)
    {
        IdAcademia = idAcademia;
        NomeAcademia = nomeAcademia;
        ProfessorNome = professorNome;
    }

    public Academia()
    {
    }

    public override string ToString()
    {
        return
            $"{nameof(IdAcademia)}: {IdAcademia}, {nameof(NomeAcademia)}: {NomeAcademia}, {nameof(ProfessorNome)}: {ProfessorNome}";
    }
}