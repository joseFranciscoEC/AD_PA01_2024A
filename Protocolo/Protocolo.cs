
// ****************************************************************
// Práctica 07: Gestión de Versiones e Integración Continua (GitHub)
// Proyecto: AD_PA01_2024A (Cliente / Servidor / Protocolo)
// Archivo: Protocolo.cs
// Descripción: clases Pedido, Respuesta y Protocolo (HazOperacion y ResolverPedido).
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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Protocolo
{
    // Representa una solicitud enviada por el cliente: comando y parámetros.
    public class Pedido
    {
        public string Comando { get; set; }
        public string[] Parametros { get; set; }

        // Separa el comando de sus parámetros y normaliza su escritura.
        public static Pedido Procesar(string mensaje)
        {
            var partes = mensaje.Split(' ');
            return new Pedido
            {
                Comando = partes[0].ToUpper(),
                Parametros = partes.Skip(1).ToArray()
            };
        }

        // Reconstruye el pedido como una cadena para transmitirlo por la red.
        public override string ToString()
        {
            return $"{Comando} {string.Join(" ", Parametros)}";
        }
    }

    // Representa la respuesta del servidor mediante un estado y un mensaje.
    public class Respuesta
    {
        public string Estado { get; set; }
        public string Mensaje { get; set; }

        // Separa el estado del mensaje recibido.
        public static Respuesta Procesar(string mensaje)
        {
            var partes = mensaje.Split(' ');
            return new Respuesta
            {
                Estado = partes[0],
                Mensaje = string.Join(" ", partes.Skip(1).ToArray())
            };
        }

        public override string ToString()
        {
            return $"{Estado} {Mensaje}";
        }
    }

    // Centraliza las operaciones del protocolo utilizadas por el cliente y el servidor.
    public class Protocolo
    {
        // Almacena la cantidad de cálculos realizados por cada cliente.
        private readonly Dictionary<string, int> contadorClientes =
            new Dictionary<string, int>();

        // Evita accesos simultáneos al diccionario desde distintos hilos.
        private readonly object candado = new object();

        // Generador aleatorio compartido entre los clientes.
        private static readonly Random aleatorio = new Random();

        // ------------------------------------------------------------------
        // LADO CLIENTE
        // ------------------------------------------------------------------

        // Envía un pedido al servidor y espera su respuesta sin cerrar la conexión.
        public Respuesta HazOperacion(Pedido pedido, NetworkStream flujo)
        {
            if (pedido == null)
                throw new ArgumentNullException(nameof(pedido));
            if (flujo == null)
                throw new InvalidOperationException("No hay conexión con el servidor.");

            // Convierte el pedido en bytes utilizando codificación UTF-8.
            byte[] bufferTx = Encoding.UTF8.GetBytes(pedido.ToString());
            flujo.Write(bufferTx, 0, bufferTx.Length);

            // Recibe la respuesta del servidor.
            byte[] bufferRx = new byte[1024];
            int bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length);
            if (bytesRx == 0)
                throw new IOException("El servidor cerró la conexión.");

            // Convierte los bytes recibidos en texto y procesa la respuesta.
            string mensaje = Encoding.UTF8.GetString(bufferRx, 0, bytesRx);
            return Respuesta.Procesar(mensaje);
        }

        // ------------------------------------------------------------------
        // LADO SERVIDOR
        // ------------------------------------------------------------------

        // Interpreta el comando recibido y genera la respuesta correspondiente.
        public Respuesta ResolverPedido(Pedido pedido, string direccionCliente)
        {
            // Por defecto, cualquier comando no reconocido devuelve un error.
            Respuesta respuesta = new Respuesta
            { Estado = "NOK", Mensaje = "Comando no reconocido" };

            switch (pedido.Comando)
            {
                case "INGRESO":
                    // Verifica las credenciales antes de determinar el resultado del acceso.
                    if (pedido.Parametros.Length == 2 &&
                        pedido.Parametros[0] == "root" &&
                        pedido.Parametros[1] == "admin20")
                    {
                        bool concedido;

                        // Sincroniza el acceso al generador aleatorio entre los diferentes hilos.
                        lock (aleatorio) { concedido = aleatorio.Next(2) == 0; }

                        respuesta = concedido
                            ? new Respuesta
                            { Estado = "OK", Mensaje = "ACCESO_CONCEDIDO" }
                            : new Respuesta
                            { Estado = "NOK", Mensaje = "ACCESO_NEGADO" };
                    }
                    else
                    {
                        respuesta.Mensaje = "ACCESO_NEGADO";
                    }
                    break;

                case "CALCULO":
                    // Comprueba que se hayan recibido los tres parámetros esperados.
                    if (pedido.Parametros.Length == 3)
                    {
                        string placa = pedido.Parametros[2];

                        // Valida la placa y obtiene el indicador del día de restricción.
                        if (ValidarPlaca(placa))
                        {
                            byte indicadorDia = ObtenerIndicadorDia(placa);
                            respuesta = new Respuesta
                            { Estado = "OK", Mensaje = $"{placa} {indicadorDia}" };

                            // Registra el cálculo válido realizado por este cliente.
                            ContadorCliente(direccionCliente);
                        }
                        else
                        {
                            respuesta.Mensaje = "Placa no válida";
                        }
                    }
                    else
                    {
                        respuesta.Mensaje = "Número de parámetros incorrecto";
                    }
                    break;

                case "CONTADOR":
                    // Protege la consulta porque varios clientes pueden acceder simultáneamente.
                    lock (candado)
                    {
                        if (contadorClientes.ContainsKey(direccionCliente))
                        {
                            respuesta = new Respuesta
                            {
                                Estado = "OK",
                                Mensaje = contadorClientes[direccionCliente].ToString()
                            };
                        }
                        else
                        {
                            respuesta.Mensaje = "No hay solicitudes previas";
                        }
                    }
                    break;
            }

            return respuesta;
        }

        // Verifica que la placa tenga tres letras mayúsculas y cuatro dígitos.
        private static bool ValidarPlaca(string placa)
        {
            return Regex.IsMatch(placa, @"^[A-Z]{3}[0-9]{4}$");
        }

        // Obtiene el día de restricción según el último dígito de la placa.
        // Cada día se representa mediante un bit diferente.
        private static byte ObtenerIndicadorDia(string placa)
        {
            int ultimoDigito = int.Parse(placa.Substring(6, 1));
            switch (ultimoDigito)
            {
                case 1:
                case 2:
                    return 0b00100000; // Lunes
                case 3:
                case 4:
                    return 0b00010000; // Martes
                case 5:
                case 6:
                    return 0b00001000; // Miércoles
                case 7:
                case 8:
                    return 0b00000100; // Jueves
                case 9:
                case 0:
                    return 0b00000010; // Viernes
                default:
                    return 0;
            }
        }

        // Incrementa de forma segura el contador de cálculos de un cliente.
        private void ContadorCliente(string direccionCliente)
        {
            lock (candado)
            {
                int actual;

                // Recupera el contador actual; si no existe, comienza desde cero.
                contadorClientes.TryGetValue(direccionCliente, out actual);
                contadorClientes[direccionCliente] = actual + 1;
            }
        }
    }
}
