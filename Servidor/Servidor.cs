
// ****************************************************************
// Práctica 07: Gestión de Versiones e Integración Continua (GitHub)
// Proyecto: AD_PA01_2024A (Cliente / Servidor / Protocolo)
// Archivo: Servidor.cs
// Descripción: servidor TCP concurrente que delega los pedidos en Protocolo.ResolverPedido.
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
using System.IO;
using System.Text;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using Protocolo;

namespace Servidor
{
    class Servidor
    {
        // Puerto utilizado para recibir conexiones de los clientes.
        // CORRECCIÓN 1: se unificó el puerto mostrado y el utilizado por el servidor.
        private const int PUERTO = 8080;

        private static TcpListener escuchador;

        // Instancia compartida del protocolo para todos los clientes.
        // CORRECCIÓN 2: los contadores ahora están protegidos con lock en Protocolo.
        private static readonly Protocolo.Protocolo protocolo = new Protocolo.Protocolo();

        static void Main(string[] args)
        {
            try
            {
                // Inicia el servidor en todas las interfaces de red disponibles.
                escuchador = new TcpListener(IPAddress.Any, PUERTO);
                escuchador.Start();
                Console.WriteLine("Servidor inició en el puerto {0}...", PUERTO);

                // Acepta conexiones continuamente y crea un hilo para cada cliente.
                while (true)
                {
                    TcpClient cliente = escuchador.AcceptTcpClient();

                    // CORRECCIÓN 4: obtiene la dirección de forma segura para evitar
                    // que una desconexión interrumpa la aceptación de nuevos clientes.
                    Console.WriteLine("Cliente conectado, puerto: {0}",
                        ObtenerDireccion(cliente));

                    Thread hiloCliente = new Thread(ManipuladorCliente);
                    hiloCliente.Start(cliente);
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket al iniciar el servidor: " +
                    ex.Message);
            }
            finally
            {
                escuchador?.Stop();
            }
        }

        // Obtiene la dirección IP y el puerto remoto del cliente.
        private static string ObtenerDireccion(TcpClient cliente)
        {
            try
            {
                return cliente.Client.RemoteEndPoint.ToString();
            }
            catch (Exception)
            {
                return "desconocido";
            }
        }

        // Atiende las solicitudes de un cliente durante toda su conexión.
        private static void ManipuladorCliente(object obj)
        {
            TcpClient cliente = (TcpClient)obj;
            NetworkStream flujo = null;

            // Se guarda la dirección antes de que pueda cerrarse la conexión.
            string direccionCliente = ObtenerDireccion(cliente);

            try
            {
                flujo = cliente.GetStream();
                byte[] bufferTx;
                byte[] bufferRx = new byte[1024];
                int bytesRx;

                // Lee solicitudes mientras el cliente mantenga abierta la conexión.
                while ((bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length)) > 0)
                {
                    string mensajeRx =
                        Encoding.UTF8.GetString(bufferRx, 0, bytesRx);

                    // Convierte el mensaje recibido en un objeto Pedido.
                    Pedido pedido = Pedido.Procesar(mensajeRx);
                    Console.WriteLine("Se recibio: " + pedido);

                    // Delega la ejecución del comando a la clase Protocolo.
                    Respuesta respuesta =
                        protocolo.ResolverPedido(pedido, direccionCliente);
                    Console.WriteLine("Se envió: " + respuesta);

                    // Envía la respuesta al cliente mediante el flujo de red.
                    bufferTx = Encoding.UTF8.GetBytes(respuesta.ToString());
                    flujo.Write(bufferTx, 0, bufferTx.Length);
                }
            }
            catch (IOException ex)
            {
                // CORRECCIÓN 3: controla desconexiones abruptas sin detener el servidor.
                Console.WriteLine("Conexión interrumpida con {0}: {1}",
                    direccionCliente, ex.Message);
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket al manejar el cliente: " + ex.Message);
            }
            finally
            {
                // Cierra los recursos aunque ocurra un error durante la comunicación.
                flujo?.Close();
                cliente?.Close();
                Console.WriteLine("Cliente desconectado: {0}", direccionCliente);
            }
        }
    }
}
