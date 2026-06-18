using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using System.Net.Http;                         
using Newtonsoft.Json;                       

namespace invExperto
{
    public partial class Form1 : Form
    {
        // =========================================================================
        // CONFIGURACIÓN DE LA API (Reemplaza con tu clave real de Google AI Studio)
        // =========================================================================
        private const string API_KEY = "AIzaSyCm2s2xVANHHK-glcNpo5o_-WlMtGGY8do";
        private const string API_URL = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key=";

        public Form1()
        {
            InitializeComponent();
            // Vinculamos el evento Click manualmente para asegurar la ejecución
            this.cmdIA.Click += new System.EventHandler(this.cmdIA_Click);
        }

        // Método para obtener los datos de la Base de Datos
        private List<Articulo> Inventario()
        {
            var inventario = new List<Articulo>();
            string url = "Server = 3.128.144.165; DataBase = DB20182000226; User ID=julissa.castillo; Password=JC20182000226";
            SqlConnection cnx = new SqlConnection(url);
            SqlDataAdapter adpInv = new SqlDataAdapter("select * from articulo1", cnx);
            DataTable tabInv = new DataTable();
            adpInv.Fill(tabInv);

            foreach (DataRow row in tabInv.Rows)
            {
                inventario.Add(new Articulo(row));
            }

            return inventario;
        }

        // BOTÓN 1: Evaluar Motor (Sistema Experto Tradicional)
        private void cmdMotor_Click(object sender, EventArgs e)
        {
            var inventario = Inventario();
            var motor = new Motor(inventario);

            // Reglas definidas para el motor determinista
            motor.nuevaRegla(item => item.Existencia < item.Minimo,
                             item => $"[Código: {item.Codigo}] Se necesitan comprar {item.Minimo * 3 - item.Existencia} unidades.");
            motor.nuevaRegla(item => item.Existencia / item.Promedio < item.Tiempo,
                             item => $"[Código: {item.Codigo}] Peligro de desabastecimiento.");
            motor.nuevaRegla(item => item.Existencia > item.Minimo * 3,
                             item => $"[Código: {item.Codigo}] Tiene demasiadas existencias (Sobre stock).");

            var conclusiones = motor.Evaluar();

            richTextBox1.Text = "=== CONCLUSIONES DEL MOTOR EXPERTO TRADICIONAL ===\n";
            if (conclusiones.Count == 0)
            {
                richTextBox1.AppendText("\nEl inventario se encuentra en parámetros estables según las reglas.");
            }
            else
            {
                foreach (var conclusion in conclusiones)
                {
                    richTextBox1.AppendText("\n - " + conclusion);
                }
            }
        }

        // BOTÓN 2: Evaluar con IA (Enfoque Secuencial Híbrido)
        private async void cmdIA_Click(object sender, EventArgs e)
        {
            try
            {
                // Deshabilitar botón para evitar múltiples clics
                cmdIA.Enabled = false;
                richTextBox1.Text = "1/2 -> Ejecutando Motor Experto Lógico...\n";

                // 1. Obtener datos del inventario
                var listaInventario = Inventario();

                // 2. Ejecutar primero el Motor Experto para obtener las alertas matemáticas precisas
                var motor = new Motor(listaInventario);
                motor.nuevaRegla(item => item.Existencia < item.Minimo,
                                 item => $"Articulo {item.Codigo}: Requiere compra urgente de {item.Minimo * 3 - item.Existencia} unidades (Abajo del mínimo).");
                motor.nuevaRegla(item => item.Existencia / item.Promedio < item.Tiempo,
                                 item => $"Articulo {item.Codigo}: Peligro crítico de desabastecimiento (El tiempo de entrega supera la cobertura actual).");
                motor.nuevaRegla(item => item.Existencia > item.Minimo * 3,
                                 item => $"Articulo {item.Codigo}: Alerta de sobre-stock (Supera 3 veces el mínimo).");

                var alertasMotor = motor.Evaluar();

                richTextBox1.AppendText("2/2 -> Enviando contexto y alertas a la IA... Por favor espere.\n");

                // 3. Convertir datos del inventario y alertas del motor a cadenas de texto estructuradas
                string jsonInventario = JsonConvert.SerializeObject(listaInventario, Formatting.Indented);
                string textoAlertas = alertasMotor.Count > 0
                                      ? string.Join("\n", alertasMotor)
                                      : "No se detectaron anomalías automáticas por el motor.";

                // 4. Diseñar el Prompt Híbrido Avanzado
                string prompt = $"Actúa como un Consultor Senior en Cadena de Suministro y Gestión de Inventarios Inteligentes.\n\n" +
                                $"He procesado mi inventario a través de un Motor Experto basado en reglas lógicas rígidas. " +
                                $"A continuación te presento los insumos del sistema:\n\n" +
                                $"[ALERTAS GENERADAS POR EL MOTOR EXPERTO]:\n{textoAlertas}\n\n" +
                                $"[DATOS CRUDOS DEL INVENTARIO EN FORMATO JSON]:\n{jsonInventario}\n\n" +
                                $"Tu tarea es complementar el análisis del motor lógico. Por favor proporciona un reporte estructurado que incluya:\n" +
                                $"1. ANÁLISIS CRÍTICO: Una interpretación inteligente de las alertas del motor (¿Por qué está pasando esto?).\n" +
                                $"2. RECOMENDACIONES ESTRATÉGICAS: Propuestas cualitativas para mejorar el flujo (ej. negociar tiempos con proveedores, ajustar máximos/mínimos, estrategias para el sobre-stock).\n" +
                                $"3. PLAN DE ACCIÓN INMEDIATO: Pasos prioritarios numerados que el encargado de almacén debe ejecutar hoy mismo.\n\n" +
                                $"Responde en español con un tono profesional, claro y ejecutivo.";

                // 5. Estructurar el JSON para la API de Gemini
                var cuerpoPeticion = new
                {
                    contents = new[]
                    {
                        new { parts = new[] { new { text = prompt } } }
                    }
                };

                string jsonRequestBody = JsonConvert.SerializeObject(cuerpoPeticion);

                // 6. Realizar la petición HTTP asíncrona
                using (HttpClient client = new HttpClient())
                {
                    var content = new StringContent(jsonRequestBody, Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await client.PostAsync(API_URL + API_KEY, content);

                    if (response.IsSuccessStatusCode)
                    {
                        string jsonResponse = await response.Content.ReadAsStringAsync();

                        // Deserializar la respuesta estructurada de Google
                        dynamic resultado = JsonConvert.DeserializeObject(jsonResponse);
                        string respuestaIA = resultado.candidates[0].content.parts[0].text;

                        // Mostrar la combinación en el RichTextBox
                        richTextBox1.Text = "==================================================\n" +
                                             "   REPORTE  MOTOR EXPERTO + INTELIGENCIA ARTIFICIAL\n" +
                                             "==================================================\n\n" +
                                             respuestaIA;
                    }
                    else
                    {
                        string errorDetails = await response.Content.ReadAsStringAsync();
                        richTextBox1.Text = $"Error al comunicarse con la IA. Código de estado: {response.StatusCode}\nDetalles: {errorDetails}";
                    }
                }
            }
            catch (Exception ex)
            {
                richTextBox1.Text = $"Ocurrió un error inesperado en el flujo: {ex.Message}";
            }
            finally
            {
                // Re-habilitar el botón al terminar
                cmdIA.Enabled = true;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }
    }
}