using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lista ordenada de objetivos del nivel. Cada objetivo tiene un id y una cantidad requerida
/// (por ejemplo, "nodos" requiere 3). Se puede progresar en cualquier orden; el objetivo actual
/// que muestra el HUD es el primero que falta por completar.
/// </summary>
public class ObjectiveManager : MonoBehaviour
{
    [Serializable]
    public class Objetivo
    {
        public string id;
        [TextArea] public string descripcion;
        [Min(1)] public int requerido = 1;
        [Tooltip("Los objetivos opcionales no bloquean la misión principal: el HUD los muestra aparte cuando se descubren.")]
        public bool opcional;
        [NonSerialized] public int progreso;
        [NonSerialized] public bool descubierto;
        public bool Completado => progreso >= requerido;
    }

    [SerializeField] private List<Objetivo> objetivos = new List<Objetivo>();

    /// <summary>Se dispara cuando un objetivo llega a su cantidad requerida.</summary>
    public event Action<Objetivo> ObjetivoCompletado;
    /// <summary>Se dispara con cualquier progreso (para refrescar el HUD).</summary>
    public event Action Cambio;

    public IReadOnlyList<Objetivo> Objetivos => objetivos;

    public Objetivo Actual
    {
        get
        {
            foreach (var o in objetivos) if (!o.Completado && !o.opcional) return o;
            return null;
        }
    }

    /// <summary>Primer objetivo opcional descubierto y sin completar (o null).</summary>
    public Objetivo OpcionalActual
    {
        get
        {
            foreach (var o in objetivos) if (o.opcional && o.descubierto && !o.Completado) return o;
            return null;
        }
    }

    /// <summary>Hace visible un objetivo opcional en el HUD (por ejemplo, al entrar en su zona).</summary>
    public void Descubrir(string id)
    {
        Objetivo o = Buscar(id);
        if (o == null || o.descubierto) return;
        o.descubierto = true;
        Cambio?.Invoke();
    }

    private void OnEnable() { ExitTrigger.NivelCompletado += AlEscapar; }
    private void OnDisable() { ExitTrigger.NivelCompletado -= AlEscapar; }
    private void AlEscapar(GameObject jugador) { Completar("escapar"); }

    public void Progresar(string id, int cantidad = 1)
    {
        Objetivo o = Buscar(id);
        if (o == null) { Debug.LogWarning("ObjectiveManager: no existe el objetivo '" + id + "'.", this); return; }
        if (o.Completado) return;

        o.descubierto = true;
        o.progreso = Mathf.Min(o.requerido, o.progreso + cantidad);
        if (o.Completado) ObjetivoCompletado?.Invoke(o);
        Cambio?.Invoke();
    }

    public void Completar(string id)
    {
        Objetivo o = Buscar(id);
        if (o != null) Progresar(id, o.requerido - o.progreso);
    }

    public bool EstaCompletado(string id)
    {
        Objetivo o = Buscar(id);
        return o != null && o.Completado;
    }

    public int Progreso(string id) => Buscar(id)?.progreso ?? 0;
    public int Requerido(string id) => Buscar(id)?.requerido ?? 1;

    /// <summary>Texto del objetivo con su contador, por ejemplo "Reactiva los nodos eléctricos (1/3)".</summary>
    public static string Formatear(Objetivo o) =>
        o == null ? "" : o.requerido > 1 ? o.descripcion + " (" + o.progreso + "/" + o.requerido + ")" : o.descripcion;

    private Objetivo Buscar(string id) => objetivos.Find(o => o.id == id);
}
