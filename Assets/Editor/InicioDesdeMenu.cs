using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Hace que el botón Play del editor empiece siempre en el menú principal, aunque esté abierta otra escena
/// (como ocurre en una build, donde MenuPrincipal es la escena 0).
/// Se puede desactivar en Escape de la Fabrica > Empezar Play desde el menú principal, para probar
/// directamente la escena abierta. En modo batch (pruebas automáticas) no se aplica.
/// </summary>
[InitializeOnLoad]
public static class InicioDesdeMenu
{
    const string Clave = "EscapeFabrica.PlayDesdeMenu";
    const string Opcion = "Escape de la Fabrica/Empezar Play desde el menú principal";

    static InicioDesdeMenu()
    {
        EditorApplication.delayCall += Aplicar;
    }

    static bool Activo => EditorPrefs.GetBool(Clave, true);

    static void Aplicar()
    {
        if (UnityEngine.Application.isBatchMode) { EditorSceneManager.playModeStartScene = null; return; }
        EditorSceneManager.playModeStartScene = Activo
            ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ConstructorFabricaAmpliada.EscenaMenu)
            : null;
    }

    [MenuItem(Opcion)]
    static void Alternar()
    {
        EditorPrefs.SetBool(Clave, !Activo);
        Aplicar();
    }

    [MenuItem(Opcion, true)]
    static bool Validar()
    {
        Menu.SetChecked(Opcion, Activo);
        return true;
    }
}
