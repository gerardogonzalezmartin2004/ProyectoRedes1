using System;
using Unity.Netcode;
using UnityEngine;

// Zona que se activa mientras haya jugadores dentro, su tamano es el del BoxCollider en modo trigger
public class ActivadorRed : NetworkBehaviour
{
    [SerializeField] private int jugadoresNecesarios = 1;
    [SerializeField] private bool seQuedaActivado = false; // si es true basta con pisarlo una vez
    [SerializeField] private float segundosDeMargen = 0f; // 0: se apaga nada mas salir
    [SerializeField] private BoxCollider zona;
    [SerializeField] private Renderer modelo;
    [SerializeField] private Color colorApagado = new Color(0.8f, 0.2f, 0.2f);
    [SerializeField] private Color colorEncendido = new Color(0.2f, 0.9f, 0.4f);

    // NetworkVariable para que quien entra tarde vea tambien las plataformas ya activadas
    private NetworkVariable<bool> activo = new NetworkVariable<bool>();
    public bool Activo => activo.Value;
    public event Action AlCambiar;
    private float ultimaVezPisado = 0f; // solo lo usa el servidor

    public override void OnNetworkSpawn()
    {
        activo.OnValueChanged += Avisar;
        Avisar(false, activo.Value);
    }

    public override void OnNetworkDespawn()
    {
        activo.OnValueChanged -= Avisar;
    }

    // Llega a todos los PC, cambia el color y avisa a los objetos que dependen de este activador
    private void Avisar(bool anterior, bool actual)
    {
        modelo.material.color = actual ? colorEncendido : colorApagado;// esta ? tb puede significar: if (actual) modelo.material.color = colorEncendido; else modelo.material.color = colorApagado;
        AlCambiar?.Invoke();// el ? es otra forma de escribir: if (AlCambiar != null) AlCambiar();
    }

    // Solo decide el servidor, los clientes reciben el resultado
    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) 
        {
            return;

        }
        if (JugadoresDentro() >= jugadoresNecesarios)
        {
            ultimaVezPisado = Time.time;
            activo.Value = true;
        }
        else if (!seQuedaActivado && Time.time - ultimaVezPisado > segundosDeMargen) 
        {
            activo.Value = false;

        }
    }

    // Se cuenta cada vez en lugar de usar OnTriggerExit, que no salta si el dron te devuelve a la salida o te desconectas
    private int JugadoresDentro()
    {
        int jugadores = 0;
        Vector3 centro = zona.transform.TransformPoint(zona.center);
        Vector3 mitad = Vector3.Scale(zona.size, zona.transform.lossyScale) / 2f;
        foreach (Collider dentro in Physics.OverlapBox(centro, mitad, zona.transform.rotation))
        {
            if (dentro is CharacterController) 
            {
                jugadores++;

            }
        }
        return jugadores;
    }
}
