using System.Collections.ObjectModel;

namespace SocioMobileApp.ViewModels;

public static class Sincronizar
{
    /// <summary>
    /// Actualiza la lista visible tocando solo lo que cambió. Vaciarla y volver a llenarla en cada sondeo
    /// devolvía el scroll al principio cada 12 segundos.
    /// </summary>
    public static void Aplicar<T>(ObservableCollection<T> visible, IReadOnlyList<T> nuevos, Func<T, string> id, Func<T, string> firma)
    {
        var vigentes = nuevos.Select(id).ToHashSet();
        for (var i = visible.Count - 1; i >= 0; i--)
            if (!vigentes.Contains(id(visible[i]))) visible.RemoveAt(i);

        for (var i = 0; i < nuevos.Count; i++)
        {
            var nuevo = nuevos[i];
            var actual = -1;
            for (var j = i; j < visible.Count; j++)
                if (id(visible[j]) == id(nuevo)) { actual = j; break; }

            if (actual < 0) { visible.Insert(i, nuevo); continue; }
            if (actual != i) visible.Move(actual, i);
            if (firma(visible[i]) != firma(nuevo)) visible[i] = nuevo;
        }
    }
}
