using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class MatchSimulator : MonoBehaviour
{
    [Header("UI General")]
    public TextMeshProUGUI textoNarrativo;
    public GameObject panelDecision;
    public GameObject panelNarrativo; 
    public TextMeshProUGUI tituloPausa;
    public TextMeshProUGUI textoMarcadorHUD; 
    
    [Header("Stamina")]
    public Slider barraStamina;
    public TextMeshProUGUI textoNivelEsfuerzo;
    
    [Header("Paneles UI")]
    public GameObject panelFeedback; 
    public TextMeshProUGUI textoFeedback; 
    public GameObject panelMedioTiempo; 

    [Header("Controles y Prefabs")]
    public BallInput ballInput;
    public GameObject defensorPrefab; 
    public GameObject defensorPrefab2; 
    public GameObject companeroPrefab; 
    public GameObject checkpointRegate; 

    [Header("Cámaras")]
    public GameObject camaraGeneral;
    public GameObject camaraAreaRival;
    public GameObject camaraMedioCampo;

    private int minutoActual = 0;
    private bool simulando = true;
    private int nivelEsfuerzoActual = 2; 
    private float staminaActual = 100f;
    private bool jugadorSustituido = false;
    
    private int golesFavor = 0;
    private int golesContra = 0;
    private int momentumAtaque = 0; 
    private bool jugadaActiva = false; 
    private bool segundoTiempoIniciado = false;
    
    private float posicionCanchaCronologia = -3.25f;
    private float posicionCanchaJugada = 0f;
    private float baseCanchaY = -0.5f; 
    
    private float limiteAnchoCancha = 3.5f;
    private float limiteAltoCancha = 4.25f; 
    
    private GameObject canchaContenedor;
    private string historialCompleto = "";
    private ScrollRect scrollRelatoRect;

    void Start()
    {
        canchaContenedor = GameObject.Find("CanchaContenedor");
        if (canchaContenedor != null)
        {
            canchaContenedor.transform.localScale = new Vector3(0.85f, 0.85f, 1f); 
        }

        // Ajuste forzado del Checkpoint Verde para que NUNCA se salga de la cancha
        if (checkpointRegate != null)
        {
            checkpointRegate.transform.localScale = new Vector3(6.5f, 1.2f, 1f);
        }

        if (ballInput != null) ballInput.enabled = false;
        if (textoNarrativo != null) scrollRelatoRect = textoNarrativo.GetComponentInParent<ScrollRect>();

        if (panelDecision != null) panelDecision.SetActive(false);
        if (panelFeedback != null) panelFeedback.SetActive(false);
        if (panelMedioTiempo != null) panelMedioTiempo.SetActive(false);
        
        SetVisibilidadCronologia(true); // Aseguramos que inicie visible
        ActualizarUIEsfuerzo();
        ActualizarMarcadorHUD(); 
        StartCoroutine(SimularPartido());
    }

    void Update()
    {
        if (jugadaActiva && ballInput != null)
        {
            Vector2 pos = ballInput.transform.position;
            float centroActualX = (panelNarrativo != null && panelNarrativo.GetComponent<CanvasGroup>() != null && panelNarrativo.GetComponent<CanvasGroup>().alpha > 0.5f) ? posicionCanchaCronologia : posicionCanchaJugada;

            bool salioX = pos.x < (centroActualX - limiteAnchoCancha) || pos.x > (centroActualX + limiteAnchoCancha);
            bool salioY = pos.y < (baseCanchaY - limiteAltoCancha) || pos.y > (baseCanchaY + limiteAltoCancha);

            if (salioX || salioY)
            {
                EventManager.TriggerBalonPerdido();
            }
        }
    }

    void OnEnable() 
    { 
        EventManager.OnBallStolen += LamentoRobo; 
        EventManager.OnGolAnotado += CelebrarGol;
        EventManager.OnBalonPerdido += LamentoBalonPerdido; 
        EventManager.OnPaseExitoso += CelebrarPase;
        EventManager.OnRegateExitoso += CelebrarRegate; 
        EventManager.OnPlayerStartedAiming += GastarStaminaPorAccion;
    }
    
    void OnDisable() 
    { 
        EventManager.OnBallStolen -= LamentoRobo; 
        EventManager.OnGolAnotado -= CelebrarGol;
        EventManager.OnBalonPerdido -= LamentoBalonPerdido;
        EventManager.OnPaseExitoso -= CelebrarPase;
        EventManager.OnRegateExitoso -= CelebrarRegate; 
        EventManager.OnPlayerStartedAiming -= GastarStaminaPorAccion;
    }

    private void DesplazarCancha(float posicionX)
    {
        if (canchaContenedor != null)
        {
            canchaContenedor.transform.position = new Vector3(posicionX, baseCanchaY, 0f);
        }
    }

    // LA MAGIA REAL: Ocultamos el panel volviéndolo transparente.
    // Esto evita que Unity destruya el tamaño del ScrollRect y arregla el parpadeo para siempre.
    private void SetVisibilidadCronologia(bool visible)
    {
        if (panelNarrativo != null)
        {
            CanvasGroup cg = panelNarrativo.GetComponent<CanvasGroup>();
            if (cg == null) cg = panelNarrativo.AddComponent<CanvasGroup>();
            
            cg.alpha = visible ? 1f : 0f;
            cg.interactable = visible;
            cg.blocksRaycasts = visible;
        }
    }

    private void AgregarLineaCronologia(string nuevaLinea)
    {
        Debug.Log($"[DEBUG CRONOLOGIA] Añadiendo línea: {nuevaLinea}");
        
        if (string.IsNullOrEmpty(historialCompleto)) 
            historialCompleto = nuevaLinea;
        else 
            historialCompleto += "\n\n" + nuevaLinea;

        if (textoNarrativo != null)
        {
            textoNarrativo.text = historialCompleto;
            Debug.Log($"[DEBUG CRONOLOGIA] Texto actual en pantalla mide: {textoNarrativo.text.Length} caracteres.");
        }
    }

    void LateUpdate()
    {
        // Alerta de seguridad: Si alguien borra el texto en secreto, la consola lo grita
        if (textoNarrativo != null && string.IsNullOrEmpty(textoNarrativo.text) && !string.IsNullOrEmpty(historialCompleto))
        {
            Debug.LogWarning("[ALERTA DEPURACIÓN] ¡El texto narrativo fue vaciado en este frame por un script o evento externo!");
        }
    }

    IEnumerator SimularPartido()
    {
        if (minutoActual == 0) AgregarLineaCronologia("<color=#FFD700><b>¡PITAZO INICIAL! Comienza el partido.</b></color>");
        
        DesplazarCancha(posicionCanchaCronologia);
        ActivarCamara(camaraGeneral, 0f, baseCanchaY);
        EsconderJugadores();

        while (minutoActual < 90)
        {
            if (simulando)
            {
                int minutosAvanzados = Random.Range(2, 6);
                minutoActual += minutosAvanzados; 
                
                if (!jugadorSustituido)
                {
                    staminaActual -= (nivelEsfuerzoActual == 1 ? 1.5f : (nivelEsfuerzoActual == 2 ? 3f : 6f)) * minutosAvanzados;
                    VerificarSustitucion();
                }
                
                if (minutoActual >= 45 && !segundoTiempoIniciado)
                {
                    minutoActual = 45;
                    ActualizarMarcadorHUD();
                    AgregarLineaCronologia("<color=#FFD700><b>Minuto 45': ¡FIN DEL PRIMER TIEMPO!</b></color>");
                    MostrarMedioTiempo();
                    yield break; 
                }
                
                if (minutoActual > 90) minutoActual = 90;
                
                ActualizarMarcadorHUD(); 
                ActualizarUIEsfuerzo();
                AgregarLineaCronologia($"<color=#B0C4DE>Minuto {minutoActual}':</color> " + GenerarRelato());

                if (!jugadorSustituido)
                {
                    if (Random.Range(0, 100) < (12f * nivelEsfuerzoActual) && minutoActual > 5 && minutoActual < 90)
                    {
                        yield return new WaitForSeconds(2.0f); // Pausa para leer la cronología
                        StartCoroutine(SecuenciaPresentarJugada()); 
                        yield break; 
                    }
                }
            }
            yield return new WaitForSeconds(2.2f); 
        }
        ActualizarMarcadorHUD();
        AgregarLineaCronologia($"<color=#FFD700><b>¡FINAL DEL PARTIDO! {golesFavor} - {golesContra}</b></color>");
    }

    private void VerificarSustitucion()
    {
        if (staminaActual <= 0f && !jugadorSustituido)
        {
            staminaActual = 0f;
            jugadorSustituido = true;
            AgregarLineaCronologia($"<color=#FF4444><b>Minuto {minutoActual}': ¡CAMBIO! Sustituido por agotamiento.</b></color>");
        }
    }

    private void GastarStaminaPorAccion()
    {
        if (!jugadorSustituido)
        {
            staminaActual -= 5f; 
            VerificarSustitucion();
            ActualizarUIEsfuerzo();
        }
    }

    private void MostrarMedioTiempo()
    {
        simulando = false;
        if (panelMedioTiempo != null) panelMedioTiempo.SetActive(true);
    }

    public void BotonContinuarSegundoTiempo()
    {
        if (panelMedioTiempo != null) panelMedioTiempo.SetActive(false);
        segundoTiempoIniciado = true;
        simulando = true;
        
        if (!jugadorSustituido)
        {
            staminaActual = Mathf.Clamp(staminaActual + 30f, 0f, 100f);
            ActualizarUIEsfuerzo();
        }

        AgregarLineaCronologia("<color=#FFD700><b>Minuto 45': ¡Arranca la segunda mitad!</b></color>");
        StartCoroutine(SimularPartido());
    }

    private string GenerarRelato()
    {
        string[] relatos = { "El equipo toca el balón.", "Fuerte entrada en el medio.", "La defensa despeja." };
        if (Random.Range(0, 100) < 5)
        {
            golesContra++;
            momentumAtaque = 0; 
            return "<color=#FF6B6B><b>¡GOL DEL RIVAL! Un descuido termina en la red.</b></color>";
        }
        return relatos[Random.Range(0, relatos.Length)];
    }

    private void ActualizarMarcadorHUD()
    {
        if (textoMarcadorHUD != null) textoMarcadorHUD.text = $"NUESTRO EQUIPO   {golesFavor} - {golesContra}   RIVAL      |      MIN: {minutoActual}'";
    }

    private IEnumerator SecuenciaPresentarJugada()
    {
        simulando = false;
        jugadaActiva = false;

        if (ballInput != null) { ballInput.ResetearEstadoInput(); ballInput.enabled = false; }
        
        // En vez de apagarlo, lo volvemos transparente
        SetVisibilidadCronologia(false);
        
        DesplazarCancha(posicionCanchaJugada);

        int tipoJugada = (momentumAtaque >= 2) ? 1 : Random.Range(0, 3); 
        PrepararEscenario(tipoJugada);

        yield return new WaitForSeconds(0.95f); 
        if (panelDecision != null) panelDecision.SetActive(true);
    }

    private void PrepararEscenario(int tipoJugada)
    {
        EsconderJugadores();
        ballInput.modoDribbling = false; 
        
        if (tipoJugada == 0) 
        {
            tituloPausa.text = "¡OPORTUNIDAD DE PASE!";
            ActivarCamara(camaraMedioCampo, posicionCanchaJugada, baseCanchaY);
            ballInput.transform.position = new Vector2(posicionCanchaJugada, baseCanchaY - 1.2f);
            if (companeroPrefab != null) companeroPrefab.transform.position = new Vector2(posicionCanchaJugada + 1.2f, baseCanchaY + 1.2f);
            if (defensorPrefab != null) defensorPrefab.transform.position = new Vector2(posicionCanchaJugada + 0.35f, baseCanchaY + 0.1f); 
        }
        else if (tipoJugada == 1) 
        {
            tituloPausa.text = "¡TIRO AL ARCO!";
            ActivarCamara(camaraAreaRival, posicionCanchaJugada, baseCanchaY + 2.0f);
            ballInput.transform.position = new Vector2(posicionCanchaJugada, baseCanchaY + 0.5f); 
            if (defensorPrefab != null) defensorPrefab.transform.position = new Vector2(posicionCanchaJugada, baseCanchaY + 2.8f); 
        }
        else 
        {
            tituloPausa.text = "¡ENCARA Y REGATEA!";
            ballInput.modoDribbling = true; 
            ActivarCamara(camaraMedioCampo, posicionCanchaJugada, baseCanchaY + 0.15f);
            ballInput.transform.position = new Vector2(posicionCanchaJugada, baseCanchaY - 1.5f); 
            if (defensorPrefab != null) defensorPrefab.transform.position = new Vector2(posicionCanchaJugada - 1.15f, baseCanchaY - 0.1f);
            if (defensorPrefab2 != null) defensorPrefab2.transform.position = new Vector2(posicionCanchaJugada + 1.15f, baseCanchaY + 0.85f);
            if (checkpointRegate != null) checkpointRegate.transform.position = new Vector2(posicionCanchaJugada, baseCanchaY + 2.2f);
        }
    }

    private void ActivarCamara(GameObject camaraActiva, float x, float y)
    {
        camaraGeneral.SetActive(false);
        camaraAreaRival.SetActive(false);
        camaraMedioCampo.SetActive(false);
        camaraActiva.transform.position = new Vector3(x, y, -10f);
        camaraActiva.SetActive(true);
    }

    private void EsconderJugadores()
    {
        ballInput.transform.position = new Vector2(100, 100);
        ballInput.modoDribbling = false; 
        if (defensorPrefab != null) defensorPrefab.transform.position = new Vector2(100, 100);
        if (defensorPrefab2 != null) defensorPrefab2.transform.position = new Vector2(100, 100);
        if (companeroPrefab != null) companeroPrefab.transform.position = new Vector2(100, 100);
        if (checkpointRegate != null) checkpointRegate.transform.position = new Vector2(100, 100);
    }

    private void ActualizarUIEsfuerzo()
    {
        if (textoNivelEsfuerzo != null)
        {
            textoNivelEsfuerzo.text = nivelEsfuerzoActual == 1 ? "Rendimiento:\nBAJO" : (nivelEsfuerzoActual == 2 ? "Rendimiento:\nNORMAL" : "Rendimiento:\nALTO");
        }
        
        // LA SOLUCIÓN DE LA BARRA AL MÍNIMO: Multiplicamos por el MaxValue configurado en tu Inspector (100)
        if (barraStamina != null) 
        {
            barraStamina.value = (staminaActual / 100f) * barraStamina.maxValue;
        }
    }

    public void CambiarEsfuerzoBajo() { nivelEsfuerzoActual = 1; ActualizarUIEsfuerzo(); }
    public void CambiarEsfuerzoNormal() { nivelEsfuerzoActual = 2; ActualizarUIEsfuerzo(); }
    public void CambiarEsfuerzoAlto() { nivelEsfuerzoActual = 3; ActualizarUIEsfuerzo(); }

    public void EntrarALaCancha()
    {
        if (panelDecision != null) panelDecision.SetActive(false);
        Time.timeScale = 1f;
        if (ballInput != null) ballInput.enabled = true;
        jugadaActiva = true; 
    }

    private void LamentoRobo()
    {
        if (!jugadaActiva) return; 
        jugadaActiva = false; momentumAtaque = 0; 
        AgregarLineaCronologia($"<color=#FF6B6B><b>Minuto {minutoActual}' [ROBO]:</b> ¡La defensa nos quita el balón!</color>");
        StartCoroutine(MostrarFeedbackYContinuar("¡BALÓN ROBADO!"));
    }

    private void CelebrarGol()
    {
        if (!jugadaActiva) return;
        jugadaActiva = false; golesFavor++; momentumAtaque = 0; ActualizarMarcadorHUD(); 
        AgregarLineaCronologia($"<color=#FFD700><b>Minuto {minutoActual}' [¡GOLAZO!]: ¡GOOOOOOOOL! Definición implacable.</b></color>");
        StartCoroutine(MostrarFeedbackYContinuar("¡GOOOOOOOOL!"));
    }
    
    private void LamentoBalonPerdido()
    {
        if (!jugadaActiva) return;
        jugadaActiva = false; momentumAtaque = 0;
        AgregarLineaCronologia($"<color=#FFA07A><b>Minuto {minutoActual}' [DESVIADO]:</b> El balón se pierde fuera.</color>");
        StartCoroutine(MostrarFeedbackYContinuar("¡JUGADA FALLIDA!"));
    }

    private void CelebrarPase()
    {
        if (!jugadaActiva) return;
        jugadaActiva = false; momentumAtaque++; 
        AgregarLineaCronologia($"<color=#52FF78><b>Minuto {minutoActual}' [PASE EXITOSO]:</b> ¡Gran habilitación!</color>");
        StartCoroutine(MostrarFeedbackYContinuar("¡ASISTENCIA PERFECTA!"));
    }

    private void CelebrarRegate()
    {
        if (!jugadaActiva) return;
        jugadaActiva = false; momentumAtaque++; 
        AgregarLineaCronologia($"<color=#52FF78><b>Minuto {minutoActual}' [REGATE EXITOSO]:</b> ¡Tremenda gambeta!</color>");
        StartCoroutine(MostrarFeedbackYContinuar("¡REGATE IMPECABLE!"));
    }

    private IEnumerator MostrarFeedbackYContinuar(string titulo)
    {
        Rigidbody2D rb = ballInput.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f; }
        if (ballInput != null) ballInput.enabled = false;

        if (panelFeedback != null && textoFeedback != null)
        {
            panelFeedback.transform.SetAsLastSibling();
            panelFeedback.SetActive(true);
            textoFeedback.text = $"<b>{titulo}</b>";
        }
        
        yield return new WaitForSeconds(1.8f); 
        if (panelFeedback != null) panelFeedback.SetActive(false);
        
        DesplazarCancha(posicionCanchaCronologia);
        ActivarCamara(camaraGeneral, 0f, baseCanchaY);
        
        // Volvemos a hacer visible la cronología suavemente
        SetVisibilidadCronologia(true);
        simulando = true; 
        EsconderJugadores();
        
        yield return new WaitForSeconds(1f); 
        StartCoroutine(SimularPartido()); 
    }
}