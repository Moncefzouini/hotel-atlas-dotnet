namespace Hotel.Core.Modeles;

public interface IValidable
{
    string? Valider();
}

public interface IExportable
{
    string EnTeteCsv { get; }
    string LigneCsv();
}
