using UnityEngine;

// Aparece o desaparece segun sus activadores, SetActive quita a la vez lo visual y la colision
public class ObjetoActivable : MonoBehaviour
{
    [SerializeField] private ActivadorRed[] activadores;
    [SerializeField] private bool necesitaTodos = false; // false: basta con un activador
    [SerializeField] private bool desaparece = false; // true para puertas: esta puesto y se quita

    // Los eventos llegan aunque el objeto este apagado, por eso se suscribe en Awake y no en OnEnable
    private void Awake()
    {
        foreach (ActivadorRed activador in activadores) activador.AlCambiar += Actualizar;
        Actualizar();
    }

    private void OnDestroy()
    {
        foreach (ActivadorRed activador in activadores)
        {
            if (activador != null) activador.AlCambiar -= Actualizar;
        }
    }

    private void Actualizar()
    {
        int encendidos = 0;
        foreach (ActivadorRed activador in activadores)
        {
            if (activador.Activo) encendidos++;
        }
        bool activado = necesitaTodos ? encendidos == activadores.Length : encendidos > 0;
        gameObject.SetActive(activado != desaparece);
    }
}
