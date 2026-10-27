/// <summary>
/// Lista única de los niveles jugables: escena, título, descripción y vista previa (Resources/Previews).
/// La usan el selector de niveles del menú, la pantalla de victoria (siguiente nivel) y los constructores,
/// para que los nombres de escena no queden repetidos de forma inconsistente.
/// </summary>
public static class CatalogoNiveles
{
    public struct Nivel
    {
        public string escena, titulo, subtitulo, descripcion, vistaPrevia;
    }

    public const string EscenaMenu = "MenuPrincipal";
    public const string EscenaNivel1 = "Nivel_FabricaAmpliada";
    public const string EscenaNivel2 = "Nivel_Nucleo";

    public static readonly Nivel[] Niveles =
    {
        new Nivel
        {
            escena = EscenaNivel1, titulo = "NIVEL 1 · LA FÁBRICA", subtitulo = "Escape de la planta de producción",
            descripcion = "Recupera la tarjeta, reactiva los nodos con el pulso y activa la evacuación para escapar por la salida norte.",
            vistaPrevia = "Previews/Nivel1",
        },
        new Nivel
        {
            escena = EscenaNivel2, titulo = "NIVEL 2 · EL NÚCLEO", subtitulo = "Complejo central y GUARDIAN-01",
            descripcion = "Ocho sectores conectados: restaura la energía, arranca la producción, desbloquea la seguridad y apaga el reactor.",
            vistaPrevia = "Previews/Nivel2",
        },
    };

    /// <summary>Índice del nivel con esa escena, o -1.</summary>
    public static int Indice(string escena)
    {
        for (int i = 0; i < Niveles.Length; i++) if (Niveles[i].escena == escena) return i;
        return -1;
    }

    /// <summary>Escena del nivel siguiente a "escena" ("" si es el último).</summary>
    public static string Siguiente(string escena)
    {
        int i = Indice(escena);
        return i >= 0 && i + 1 < Niveles.Length ? Niveles[i + 1].escena : "";
    }
}
