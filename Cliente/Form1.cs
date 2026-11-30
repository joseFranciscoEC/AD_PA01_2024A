
// ****************************************************************
// Práctica 07: Gestión de Versiones e Integración Continua (GitHub)
// Proyecto: AD_PA01_2024A (Cliente / Servidor / Protocolo)
// Archivo: Form1.cs
// Descripción: interfaz del validador de placas que usa Protocolo.HazOperacion.
// José Salazar
// Fecha de realización: 30/11/2026
// Fecha de entrega: 30/11/2026
// Resultados:
//  * La práctica permitió gestionar con Git y GitHub un proyecto de Visual Studio: se completó el
//   módulo de Microsoft Learn, se clonó el repositorio AD_PA01_2024A, se creó la clase Protocolo
//   (HazOperacion y ResolverPedido), se adaptaron el cliente y el servidor para usarla, se
//   corrigieron los defectos del servidor y se publicaron los cambios en un repositorio propio
//   mediante commits separados.
// Conclusiones:
//  * José Salazar: Concentrar HazOperacion y ResolverPedido en la clase Protocolo deja un único
//  punto de definición del protocolo para el cliente y el servidor. Un servidor con un hilo por
//  cliente debe sincronizar el estado compartido y capturar IOException y SocketException; de lo
//  contrario, la desconexión de un cliente puede afectar a todo el servicio. Separar los cambios
//  en commits distintos facilita revisarlos y revertirlos.
// Recomendaciones:
//  * José Salazar: Verificar con git remote -v el destino antes del primer push, porque el
//  repositorio clonado pertenece a otro usuario y no admite escritura. Probar el cierre abrupto
//  de un cliente además de los casos correctos. Como paso siguiente, automatizar la compilación
//  con GitHub Actions (integración continua).
// ****************************************************************
using System;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Net.Sockets;
using Protocolo;

namespace Cliente
{
    public partial class FrmValidador : Form
    {
        private TcpClient remoto;
        private NetworkStream flujo;

        // Centraliza el envío y la recepción de pedidos mediante el protocolo.
        private readonly Protocolo.Protocolo protocolo = new Protocolo.Protocolo();

        public FrmValidador()
        {
            InitializeComponent();
        }

        private void FrmValidador_Load(object sender, EventArgs e)
        {
            try
            {
                // Establece la conexión TCP con el servidor.
                remoto = new TcpClient("127.0.0.1", 8080);
                flujo = remoto.GetStream();
            }
            catch (SocketException ex)
            {
                // CORRECCIÓN: se evita cerrar la conexión inmediatamente después
                // de establecerla; solo se liberan los recursos si ocurre un error.
                flujo?.Close();
                remoto?.Close();
                flujo = null;
                MessageBox.Show("No se puedo establecer conexión " + ex.Message,
                    "ERROR");
            }

            // Deshabilita las opciones hasta que el usuario inicie sesión.
            panPlaca.Enabled = false;
            chkLunes.Enabled = false;
            chkMartes.Enabled = false;
            chkMiercoles.Enabled = false;
            chkJueves.Enabled = false;
            chkViernes.Enabled = false;
            chkDomingo.Enabled = false;
            chkSabado.Enabled = false;
        }

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            // Obtiene las credenciales ingresadas en el formulario.
            string usuario = txtUsuario.Text;
            string contraseña = txtPassword.Text;
            if (usuario == "" || contraseña == "")
            {
                MessageBox.Show("Se requiere el ingreso de usuario y contraseña",
                    "ADVERTENCIA");
                return;
            }

            // Construye el pedido de autenticación.
            Pedido pedido = new Pedido
            {
                Comando = "INGRESO",
                Parametros = new[] { usuario, contraseña }
            };

            Respuesta respuesta = EjecutarOperacion(pedido);
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error", "ERROR");
                return;
            }

            // Habilita el panel de placas si el servidor concede el acceso.
            if (respuesta.Estado == "OK" && respuesta.Mensaje == "ACCESO_CONCEDIDO")
            {
                panPlaca.Enabled = true;
                panLogin.Enabled = false;
                MessageBox.Show("Acceso concedido", "INFORMACIÓN");
                txtModelo.Focus();
            }
            else if (respuesta.Estado == "NOK" && respuesta.Mensaje == "ACCESO_NEGADO")
            {
                panPlaca.Enabled = false;
                panLogin.Enabled = true;
                MessageBox.Show("No se pudo ingresar, revise credenciales",
                    "ERROR");
                txtUsuario.Focus();
            }
        }

        // Ejecuta el pedido mediante Protocolo y controla los errores de comunicación.
        private Respuesta EjecutarOperacion(Pedido pedido)
        {
            try
            {
                return protocolo.HazOperacion(pedido, flujo);
            }
            catch (InvalidOperationException)
            {
                MessageBox.Show("No hay conexión", "ERROR");
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show("Error al intentar transmitir " + ex.Message,
                    "ERROR");
            }
            return null;
        }

        private void btnConsultar_Click(object sender, EventArgs e)
        {
            // Recupera los datos ingresados para consultar la restricción vehicular.
            string modelo = txtModelo.Text;
            string marca = txtMarca.Text;
            string placa = txtPlaca.Text;

            // Construye el pedido CALCULO con sus tres parámetros.
            Pedido pedido = new Pedido
            {
                Comando = "CALCULO",
                Parametros = new[] { modelo, marca, placa }
            };

            Respuesta respuesta = EjecutarOperacion(pedido);
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error", "ERROR");
                return;
            }

            if (respuesta.Estado == "NOK")
            {
                // Limpia los días si el servidor devuelve un error.
                MessageBox.Show("Error en la solicitud.", "ERROR");
                chkLunes.Checked = false;
                chkMartes.Checked = false;
                chkMiercoles.Checked = false;
                chkJueves.Checked = false;
                chkViernes.Checked = false;
            }
            else
            {
                // Extrae el indicador binario recibido para identificar el día.
                var partes = respuesta.Mensaje.Split(' ');
                MessageBox.Show("Se recibió: " + respuesta.Mensaje,
                    "INFORMACIÓN");
                byte resultado = Byte.Parse(partes[1]);

                // Marca el día correspondiente según el indicador devuelto por el servidor.
                switch (resultado)
                {
                    case 0b00100000:
                        chkLunes.Checked = true;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00010000:
                        chkMartes.Checked = true;
                        chkLunes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00001000:
                        chkMiercoles.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00000100:
                        chkJueves.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00000010:
                        chkViernes.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        break;
                    default:
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                }
            }
        }

        private void btnNumConsultas_Click(object sender, EventArgs e)
        {
            String mensaje = "hola";

            // Solicita al servidor el número de cálculos realizados por este cliente.
            Pedido pedido = new Pedido
            {
                Comando = "CONTADOR",
                Parametros = new[] { mensaje }
            };

            Respuesta respuesta = EjecutarOperacion(pedido);
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error", "ERROR");
                return;
            }

            if (respuesta.Estado == "NOK")
            {
                MessageBox.Show("Error en la solicitud.", "ERROR");

            }
            else
            {
                // Muestra el contador recibido en la respuesta del servidor.
                var partes = respuesta.Mensaje.Split(' ');
                MessageBox.Show("El número de pedidos recibidos en este cliente es " + partes[0],
                    "INFORMACIÓN");
            }
        }

        private void FrmValidador_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Libera el flujo y cierra la conexión al salir del formulario.
            if (flujo != null)
                flujo.Close();
            if (remoto != null)
                if (remoto.Connected)
                    remoto.Close();
        }
    }
}
