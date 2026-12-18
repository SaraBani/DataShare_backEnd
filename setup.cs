// Crée le fichier .env avec des secrets aléatoires. À lancer une seule fois : dotnet run setup.cs
#:property PublishAot=false
using System.Security.Cryptography;

if (File.Exists(".env"))
{
    Console.WriteLine("Le fichier .env existe déjà : rien n'a été changé.");
    return;
}

var lines = File.ReadAllLines(".env.example")
    .Skip(2) // l'explication du modèle
    .Select(line => line
        .Replace("<secret-court>", RandomNumberGenerator.GetHexString(32, lowercase: true))
        .Replace("<secret>", RandomNumberGenerator.GetHexString(64, lowercase: true)));
File.WriteAllLines(".env", lines);

Console.WriteLine("Fichier .env créé. Ne l'envoyez jamais sur GitHub.");
