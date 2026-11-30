// ********************************************************************
// Práctica 07
// Gabriel García
// Fecha de realización: 29/11/2026
// Fecha de entrega: 30/11/2026
// Resultados:
//  * El código implementa un protocolo cliente-servidor sobre sockets
//    TCP, centralizando en la clase Protocolo el envío de pedidos
//    (HazOperacion) y la resolución de pedidos (ResolverPedido).
// Conclusiones:
//  * La centralización de HazOperacion y ResolverPedido en la clase
//    Protocolo evita duplicar la lógica de comunicación en el cliente
//    y en el servidor.
//  * El uso de las clases Pedido y Respuesta dentro de Protocolo
//    conserva un formato uniforme de los mensajes intercambiados.
// Recomendaciones:
//  * Se recomienda centralizar el manejo de las excepciones de red en
//    la clase Protocolo para facilitar el mantenimiento.
//  * Se recomienda mantener la conexión abierta para permitir varios
//    pedidos sobre un mismo flujo.
// ********************************************************************

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Net.Sockets;

namespace Protocolo
{
    // Representa un pedido que el cliente envía al servidor.
    public class Pedido
    {
        public string Comando { get; set; }
        public string[] Parametros { get; set; }

        // Construye un pedido a partir del mensaje de texto recibido.
        public static Pedido Procesar(string mensaje)
        {
            var partes = mensaje.Split(' ');
            return new Pedido
            {
                Comando = partes[0].ToUpper(),
                Parametros = partes.Skip(1).ToArray()
            };
        }

        public override string ToString()
        {
            return $"{Comando} {string.Join(" ", Parametros)}";
        }
    }

    // Representa la respuesta que el servidor devuelve al cliente.
    public class Respuesta
    {
        public string Estado { get; set; }
        public string Mensaje { get; set; }

        public override string ToString()
        {
            return $"{Estado} {Mensaje}";
        }
    }

    // Reúne las operaciones del protocolo que usan Pedido y Respuesta.
    public class Protocolo
    {
        // Guarda el número de pedidos atendidos por cada cliente.
        private Dictionary<string, int> listadoClientes
            = new Dictionary<string, int>();

        // Envía el pedido por el flujo y devuelve la respuesta del servidor.
        public Respuesta HazOperacion(Pedido pedido, NetworkStream flujo)
        {
            if (flujo == null)
                return null;
            try
            {
                byte[] bufferTx = Encoding.UTF8.GetBytes(
                    pedido.Comando + " " + string.Join(" ", pedido.Parametros));

                flujo.Write(bufferTx, 0, bufferTx.Length);

                byte[] bufferRx = new byte[1024];

                int bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length);

                string mensaje = Encoding.UTF8.GetString(bufferRx, 0, bytesRx);

                var partes = mensaje.Split(' ');

                return new Respuesta
                {
                    Estado = partes[0],
                    Mensaje = string.Join(" ", partes.Skip(1).ToArray())
                };
            }
            catch (SocketException)
            {
                return null;
            }
        }

        // Resuelve el pedido recibido y genera la respuesta correspondiente.
        public Respuesta ResolverPedido(Pedido pedido, string direccionCliente)
        {
            Respuesta respuesta = new Respuesta
            { Estado = "NOK", Mensaje = "Comando no reconocido" };

            switch (pedido.Comando)
            {
                case "INGRESO":
                    if (pedido.Parametros.Length == 2 &&
                        pedido.Parametros[0] == "root" &&
                        pedido.Parametros[1] == "admin20")
                    {
                        respuesta = new Random().Next(2) == 0
                            ? new Respuesta
                            {
                                Estado = "OK",
                                Mensaje = "ACCESO_CONCEDIDO"
                            }
                            : new Respuesta
                            {
                                Estado = "NOK",
                                Mensaje = "ACCESO_NEGADO"
                            };
                    }
                    else
                    {
                        respuesta.Mensaje = "ACCESO_NEGADO";
                    }
                    break;

                case "CALCULO":
                    if (pedido.Parametros.Length == 3)
                    {
                        string modelo = pedido.Parametros[0];
                        string marca = pedido.Parametros[1];
                        string placa = pedido.Parametros[2];
                        if (ValidarPlaca(placa))
                        {
                            byte indicadorDia = ObtenerIndicadorDia(placa);
                            respuesta = new Respuesta
                            {
                                Estado = "OK",
                                Mensaje = $"{placa} {indicadorDia}"
                            };
                            ContadorCliente(direccionCliente);
                        }
                        else
                        {
                            respuesta.Mensaje = "Placa no válida";
                        }
                    }
                    break;

                case "CONTADOR":
                    if (listadoClientes.ContainsKey(direccionCliente))
                    {
                        respuesta = new Respuesta
                        {
                            Estado = "OK",
                            Mensaje = listadoClientes[direccionCliente].ToString()
                        };
                    }
                    else
                    {
                        respuesta.Mensaje = "No hay solicitudes previas";
                    }
                    break;
            }

            return respuesta;
        }

        // Verifica que la placa tenga tres letras y cuatro dígitos.
        private bool ValidarPlaca(string placa)
        {
            return Regex.IsMatch(placa, @"^[A-Z]{3}[0-9]{4}$");
        }

        // Obtiene el indicador del día de pico y placa según la placa.
        private byte ObtenerIndicadorDia(string placa)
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

        // Incrementa el contador de pedidos atendidos para el cliente.
        private void ContadorCliente(string direccionCliente)
        {
            if (listadoClientes.ContainsKey(direccionCliente))
            {
                listadoClientes[direccionCliente]++;
            }
            else
            {
                listadoClientes[direccionCliente] = 1;
            }
        }
    }
}
