using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lleva el objetivo del nivel: crea los nucleos, los cuenta y pasa de escena
public class NivelManager : NetworkBehaviour
{
    [SerializeField] private NetworkObject nucleoPrefab;
    [SerializeField] private Transform[] puntosNucleo;
    [SerializeField] private bool nucleosSeMueven = false;
    [SerializeField] private NetworkObject dronPrefab;
    [SerializeField] private Transform[] rutaDron; // vacia si el nivel no tiene dron
    [SerializeField] private string siguienteEscena = "3D 2";
    [SerializeField] private string nombreNivel = "Sector 1";
    [SerializeField] private TMP_Text textoObjetivo;

    // NetworkVariable: solo escribe el servidor y quien entra tarde recibe el valor actual
    private NetworkVariable<int> nucleosRestantes = new NetworkVariable<int>();
    public int NucleosRestantes => nucleosRestantes.Value;

    public override void OnNetworkSpawn()
    {
        nucleosRestantes.OnValueChanged += ActualizarTexto;
        if (IsServer)
        {
            nucleosRestantes.Value = puntosNucleo.Length;
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += EmpezarNivel;
        }
        ActualizarTexto(0, nucleosRestantes.Value);
    }

    public override void OnNetworkDespawn()
    {
        nucleosRestantes.OnValueChanged -= ActualizarTexto;
        if (IsServer) 
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= EmpezarNivel;

        }
    }

    // Se espera a que todos hayan cargado, lo que se crea antes se pierde en los clientes al cambiar de escena
    private void EmpezarNivel(string escena, LoadSceneMode modo, List<ulong> cargados, List<ulong> sinCargar)
    {
        CrearNucleos();
        if (rutaDron.Length > 0) 
        { 
            CrearDron();
        }
    }

    // Los nucleos no estan en la escena, los crea el servidor y Spawn los replica a todos
    private void CrearNucleos()
    {
        foreach (Transform punto in puntosNucleo)
        {
            NetworkObject nucleo = Instantiate(nucleoPrefab, punto.position, Quaternion.identity);
            nucleo.GetComponent<NucleoRed>().Preparar(this, nucleosSeMueven);
            nucleo.Spawn(true);
        }
    }

    private void CrearDron()
    {
        NetworkObject dron = Instantiate(dronPrefab, rutaDron[0].position, Quaternion.identity);
        dron.GetComponent<DronEnemigo>().Preparar(rutaDron);
        dron.Spawn(true);
    }

    // Lo llama el nucleo en el servidor al desactivarse
    public void NucleoDesactivado()
    {
        nucleosRestantes.Value--;
        if (nucleosRestantes.Value == 0) 
        {
            NetworkManager.Singleton.SceneManager.LoadScene(siguienteEscena, LoadSceneMode.Single);

        }
    }

    private void ActualizarTexto(int anterior, int actual)
    {
        textoObjetivo.text = nombreNivel + "\nNúcleos por desactivar: " + actual;
    }
}
