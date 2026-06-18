using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace GestionStockVentas
{
    public abstract class Producto
    {
        public int Codigo { get; set; }
        public string Nombre { get; set; }
        public decimal Precio { get; set; }
        public int Stock { get; set; }

        public Producto(int codigo, string nombre, decimal precio, int stock)
        {
            Codigo = codigo;
            Nombre = nombre;
            Precio = precio;
            Stock = stock;
        }
        public abstract decimal CalcularPrecioFinal();
        public virtual void MostrarInfo()
        {
            Console.WriteLine($"Código: {Codigo} - {Nombre} - Precio Base: ${Precio:0.##} - Precio Final: ${CalcularPrecioFinal():0.##} - Stock: {Stock}");
        }
    }
    public class Televisor : Producto
    {
        public int Pulgadas { get; set; }
        public string TipoPantalla { get; set; }
        public Televisor(int codigo, string nombre, decimal precio, int stock, int pulgadas, string tipoPantalla)
            : base(codigo, nombre, precio, stock)
        {
            Pulgadas = pulgadas;
            TipoPantalla = tipoPantalla;
        }
        public override decimal CalcularPrecioFinal()
        {
            return Precio * 1.21m;
        }
        public override void MostrarInfo()
        {
            base.MostrarInfo();
            Console.WriteLine($" Especificaciones - Pulgadas: {Pulgadas}\" - Pantalla: {TipoPantalla}");
        }
    }
    public class Heladera : Producto
    {
        public int CapacidadLitros { get; set; }
        public string Tipo { get; set; }
        public Heladera(int codigo, string nombre, decimal precio, int stock, int capacidad, string tipo)
            : base(codigo, nombre, precio, stock)
        {
            CapacidadLitros = capacidad;
            Tipo = tipo;
        }
        public override decimal CalcularPrecioFinal()
        {
            return Precio * 1.105m;
        }
        public override void MostrarInfo()
        {
            base.MostrarInfo();
            Console.WriteLine($" Especificaciones - Capacidad: {CapacidadLitros}L - Tipo: {Tipo}");
        }
    }
    public class Lavarropas : Producto
    {
        public int CargaKg { get; set; }
        public string Tipo { get; set; }
        public Lavarropas(int codigo, string nombre, decimal precio, int stock, int carga, string tipo)
            : base(codigo, nombre, precio, stock)
        {
            CargaKg = carga;
            Tipo = tipo;
        }
        public override decimal CalcularPrecioFinal()
        {
            return Precio * 1.15m;
        }
        public override void MostrarInfo()
        {
            base.MostrarInfo();
            Console.WriteLine($" Especificaciones - Carga: {CargaKg}kg - Tipo: {Tipo}");
        }
    }
    public class Sucursal
    {
        public int Id { get; set; } 
        public string Nombre { get; set; }
        private List<Producto> inventario;
        public Sucursal(int id, string nombre)
        {
            Id = id;
            Nombre = nombre;
            inventario = new List<Producto>();
        }
        public bool ExisteCodigo(int codigo)
        {
            return BuscarProducto(codigo) != null;
        }
        public void AgregarProducto(Producto producto)
        {
            inventario.Add(producto);
        }
        public void MostrarProductos()
        {
            Console.WriteLine($"\n--- Inventario Sucursal {Nombre} ---");

            if (inventario.Count == 0)
            {
                Console.WriteLine("Sin productos.");
                return;
            }

            foreach (Producto producto in inventario)
            {
                producto.MostrarInfo();
                Console.WriteLine();
            }
        }
        public Producto? BuscarProducto(int codigo)
        {
            foreach (Producto producto in inventario)
            {
                if (producto.Codigo == codigo)
                {
                    return producto;
                }
            }
            return null;
        }
        public bool VenderProducto(int codigo, int cantidadVenta)
        {
            Producto? encontrado = BuscarProducto(codigo);

            if (encontrado == null)
            {
                Console.WriteLine("Producto no encontrado.");
                return false;
            }

            if (encontrado.Stock < cantidadVenta)
            {
                Console.WriteLine("Stock insuficiente.");
                Console.WriteLine($"Stock disponible: {encontrado.Stock}");
                return false;
            }

            decimal precioFinalUnitario = encontrado.CalcularPrecioFinal();
            decimal total = precioFinalUnitario * cantidadVenta;

            string cadenaConexion = @"Server=.\SQLEXPRESS;Database=ElectrodomesticosDB;Integrated Security=True;TrustServerCertificate=True;";
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction(); 

                string sqlBuscar = "SELECT IdProducto FROM Producto WHERE Codigo = @cod;";
                int idProducto = 0;
                using (SqlCommand cmd = new SqlCommand(sqlBuscar, conexion, transaccion))
                {
                    cmd.Parameters.AddWithValue("@cod", codigo);
                    idProducto = (int)cmd.ExecuteScalar();
                }

                string sqlVenta = "INSERT INTO Venta (IdSucursal) OUTPUT INSERTED.IdVenta VALUES (@idSucur);";
                int idVentaGenerada = 0;
                using (SqlCommand cmd = new SqlCommand(sqlVenta, conexion, transaccion))
                {
                    cmd.Parameters.AddWithValue("@idSucur", Id);
                    idVentaGenerada = (int)cmd.ExecuteScalar();
                }

                string sqlDetail = "INSERT INTO DetalleVenta (IdVenta, IdProducto, Cantidad, PrecioUnitario) VALUES (@idVenta, @idProd, @cant, @precio);";
                using (SqlCommand cmd = new SqlCommand(sqlDetail, conexion, transaccion))
                {
                    cmd.Parameters.AddWithValue("@idVenta", idVentaGenerada);
                    cmd.Parameters.AddWithValue("@idProd", idProducto);
                    cmd.Parameters.AddWithValue("@cant", cantidadVenta);
                    cmd.Parameters.AddWithValue("@precio", precioFinalUnitario);
                    cmd.ExecuteNonQuery();
                }

                string sqlUpdateStock = "UPDATE Producto SET Stock = Stock - @cant WHERE IdProducto = @idProd;";
                using (SqlCommand cmd = new SqlCommand(sqlUpdateStock, conexion, transaccion))
                {
                    cmd.Parameters.AddWithValue("@cant", cantidadVenta);
                    cmd.Parameters.AddWithValue("@idProd", idProducto);
                    cmd.ExecuteNonQuery();
                }

                transaccion.Commit(); 
            }

            encontrado.Stock -= cantidadVenta;

            Console.WriteLine("----------------------------");
            Console.WriteLine("Venta realizada con éxito.");
            Console.WriteLine($"Total: ${total:0.##}");
            Console.WriteLine($"Stock restante: {encontrado.Stock}");

            return true;
        }
        public void VaciarListaLocal()
        {
            inventario.Clear();
        }
    }

    class Program
    {
        static void Pausar()
        {
            Console.WriteLine("\nPresione una tecla para continuar...");
            Console.ReadKey();
        }
        static Sucursal SeleccionarSucursal(Sucursal centro, Sucursal norte)
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("Seleccione sucursal:");
                Console.WriteLine("1 - Centro");
                Console.WriteLine("2 - Norte");
                Console.Write("> ");

                string opcion = Console.ReadLine()!;
                if (opcion == "1") return centro;
                if (opcion == "2") return norte;

                Console.WriteLine("\nElija una opción válida.");
                Pausar();
            }
        }
        static void CargarProductosDesdeBD(Sucursal sucursal)
        {
            string cadenaConexion = @"Server=.\SQLEXPRESS;Database=ElectrodomesticosDB;Integrated Security=True;TrustServerCertificate=True;";
            sucursal.VaciarListaLocal();

            string query = @"
                SELECT p.Codigo, p.Nombre, p.Precio, p.Stock, p.TipoProducto,
                       t.Pulgadas, t.TipoPantalla,
                       h.CapacidadLitros, h.Tipo AS TipoHeladera,
                       l.CargaKg, l.Tipo AS TipoLavarropas
                FROM Producto p
                LEFT JOIN Televisor t ON p.IdProducto = t.IdProducto
                LEFT JOIN Heladera h ON p.IdProducto = h.IdProducto
                LEFT JOIN Lavarropas l ON p.IdProducto = l.IdProducto
                WHERE p.IdSucursal = @idSucursal;";

            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            {
                SqlCommand comando = new SqlCommand(query, conexion);
                comando.Parameters.AddWithValue("@idSucursal", sucursal.Id);

                conexion.Open();
                SqlDataReader lector = comando.ExecuteReader();

                while (lector.Read())
                {
                    int codigo = int.Parse(lector["Codigo"].ToString()!);
                    string nombre = lector["Nombre"].ToString()!;
                    decimal precio = decimal.Parse(lector["Precio"].ToString()!);
                    int stock = int.Parse(lector["Stock"].ToString()!);
                    string tipo = lector["TipoProducto"].ToString()!;

                    if (tipo == "Televisor")
                    {
                        int pulg = int.Parse(lector["Pulgadas"].ToString()!);
                        string pant = lector["TipoPantalla"].ToString()!;
                        sucursal.AgregarProducto(new Televisor(codigo, nombre, precio, stock, pulg, pant));
                    }
                    else if (tipo == "Heladera")
                    {
                        int cap = int.Parse(lector["CapacidadLitros"].ToString()!);
                        string t = lector["TipoHeladera"].ToString()!;
                        sucursal.AgregarProducto(new Heladera(codigo, nombre, precio, stock, cap, t));
                    }
                    else if (tipo == "Lavarropas")
                    {
                        int carga = int.Parse(lector["CargaKg"].ToString()!);
                        string t = lector["TipoLavarropas"].ToString()!;
                        sucursal.AgregarProducto(new Lavarropas(codigo, nombre, precio, stock, carga, t));
                    }
                }
            }
        }
        static void RegistrarProductoEnBD(Producto prod, int idSucursal)
        {
            string cadenaConexion = @"Server=.\SQLEXPRESS;Database=ElectrodomesticosDB;Integrated Security=True;TrustServerCertificate=True;";
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction trans = conexion.BeginTransaction())
                {
                    string tipoStr = prod.GetType().Name;

                    string sqlProd = "INSERT INTO Producto (Codigo, Nombre, Precio, Stock, TipoProducto, IdSucursal) OUTPUT INSERTED.IdProducto VALUES (@cod, @nom, @pre, @st, @tipo, @idSucur);";
                    int idProductoGenerado = 0;
                    using (SqlCommand cmd = new SqlCommand(sqlProd, conexion, trans))
                    {
                        cmd.Parameters.AddWithValue("@cod", prod.Codigo);
                        cmd.Parameters.AddWithValue("@nom", prod.Nombre);
                        cmd.Parameters.AddWithValue("@pre", prod.Precio);
                        cmd.Parameters.AddWithValue("@st", prod.Stock);
                        cmd.Parameters.AddWithValue("@tipo", tipoStr);
                        cmd.Parameters.AddWithValue("@idSucur", idSucursal);
                        idProductoGenerado = (int)cmd.ExecuteScalar();
                    }

                    if (prod is Televisor tv)
                    {
                        string sqlTv = "INSERT INTO Televisor (IdProducto, Pulgadas, TipoPantalla) VALUES (@id, @pul, @pan);";
                        using (SqlCommand cmd = new SqlCommand(sqlTv, conexion, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idProductoGenerado);
                            cmd.Parameters.AddWithValue("@pul", tv.Pulgadas);
                            cmd.Parameters.AddWithValue("@pan", tv.TipoPantalla);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else if (prod is Heladera hel)
                    {
                        string sqlHel = "INSERT INTO Heladera (IdProducto, CapacidadLitros, Tipo) VALUES (@id, @cap, @t);";
                        using (SqlCommand cmd = new SqlCommand(sqlHel, conexion, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idProductoGenerado);
                            cmd.Parameters.AddWithValue("@cap", hel.CapacidadLitros);
                            cmd.Parameters.AddWithValue("@t", hel.Tipo);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else if (prod is Lavarropas lav)
                    {
                        string sqlLav = "INSERT INTO Lavarropas (IdProducto, CargaKg, Tipo) VALUES (@id, @car, @t);";
                        using (SqlCommand cmd = new SqlCommand(sqlLav, conexion, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idProductoGenerado);
                            cmd.Parameters.AddWithValue("@car", lav.CargaKg);
                            cmd.Parameters.AddWithValue("@t", lav.Tipo);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    trans.Commit();
                }
            }
        }
        static void Main(string[] args)
        {
            Sucursal centro = new Sucursal(1, "Centro");
            Sucursal norte = new Sucursal(2, "Norte");

            try
            {
                CargarProductosDesdeBD(centro);
                CargarProductosDesdeBD(norte);
            }
            catch (Exception ex)
          {
              Console.WriteLine("Error:");
              Console.WriteLine(ex.Message);
              Pausar();
              return;
          }

            Sucursal actual = SeleccionarSucursal(centro, norte);
            bool salir = false;

            while (!salir)
            {
                Console.Clear();
                Console.WriteLine($"Sucursal actual: {actual.Nombre}");
                Console.WriteLine("----------------------------");
                Console.WriteLine("1 - Agregar producto");
                Console.WriteLine("2 - Lista de productos");
                Console.WriteLine("3 - Vender producto");
                Console.WriteLine("4 - Volver ");
                Console.WriteLine("5 - Salir");
                Console.Write("> ");

                string op = Console.ReadLine()!;

                switch (op)
                {
                    case "1":
                        Console.Clear();
                        try
                        {
                            Console.WriteLine("Agregar producto");
                            Console.WriteLine("----------------------------");
                            Console.WriteLine("Tipo de producto:\n1 - Televisor\n2 - Heladera\n3 - Lavarropas");
                            Console.Write("> ");
                            string tipo = Console.ReadLine()!;

                            int cod;
                            while (true)
                            {
                                Console.Write("Código: ");
                                cod = int.Parse(Console.ReadLine()!);

                                if (actual.ExisteCodigo(cod))
                                    Console.WriteLine("El código ya existe. Indique otro número.");
                                else
                                    break;
                            }

                            Console.Write("Nombre: ");
                            string nom = Console.ReadLine()!;
                            Console.Write("Precio base: ");
                            decimal pre = decimal.Parse(Console.ReadLine()!);
                            Console.Write("Stock: ");
                            int st = int.Parse(Console.ReadLine()!);

                            if (tipo == "1")
                            {
                                Console.Write("Pulgadas: ");
                                int pul = int.Parse(Console.ReadLine()!);
                                Console.Write("Tipo de pantalla: ");
                                string pan = Console.ReadLine()!;

                                Televisor tv = new Televisor(cod, nom, pre, st, pul, pan);
                                RegistrarProductoEnBD(tv, actual.Id); 
                                actual.AgregarProducto(tv);               
                                Console.WriteLine("\nProducto agregado correctamente.");
                            }
                            else if (tipo == "2")
                            {
                                Console.Write("Capacidad en litros: ");
                                int lit = int.Parse(Console.ReadLine()!);
                                Console.Write("Tipo de heladera: ");
                                string t = Console.ReadLine()!;

                                Heladera hel = new Heladera(cod, nom, pre, st, lit, t);
                                RegistrarProductoEnBD(hel, actual.Id); 
                                actual.AgregarProducto(hel);               
                                Console.WriteLine("\nProducto agregado correctamente.");
                            }
                            else if (tipo == "3")
                            {
                                Console.Write("Carga en kg: ");
                                int car = int.Parse(Console.ReadLine()!);
                                Console.Write("Tipo de lavarropas: ");
                                string t = Console.ReadLine()!;

                                Lavarropas lav = new Lavarropas(cod, nom, pre, st, car, t);
                                RegistrarProductoEnBD(lav, actual.Id); 
                                actual.AgregarProducto(lav);               
                                Console.WriteLine("\nProducto agregado correctamente.");
                            }
                            else
                            {
                                Console.WriteLine("\nTipo de producto no válido.");
                            }
                        }
                        catch
                        {
                            Console.WriteLine("\nError en datos.");
                        }
                        Pausar();
                        break;

                    case "2":
                        Console.Clear();
                        actual.MostrarProductos();
                        Pausar();
                        break;

                    case "3":
                        Console.Clear();
                        Console.WriteLine("Venta de producto");
                        Console.WriteLine("----------------------------");
                        int codigoVenta;
                        Producto? producto;

                        while (true)
                        {
                            Console.WriteLine("Ingrese código de producto:");
                            Console.Write("> ");
                            if (!int.TryParse(Console.ReadLine(), out codigoVenta))
                            {
                                Console.WriteLine("\nError: debe ingresar un código numérico.");
                                continue;
                            }

                            producto = actual.BuscarProducto(codigoVenta);
                            if (producto == null)
                            {
                                Console.WriteLine("\nProducto no encontrado. Intente nuevamente.\n");
                                continue;
                            }
                            break;
                        }

                        int cantidadVenta;
                        while (true)
                        {
                            Console.WriteLine("Cantidad a vender:");
                            Console.Write("> ");
                            if (!int.TryParse(Console.ReadLine(), out cantidadVenta))
                            {
                                Console.WriteLine("\nError: debe ingresar una cantidad numérica.\n");
                                continue;
                            }
                            if (cantidadVenta <= 0)
                            {
                                Console.WriteLine("\nLa cantidad debe ser mayor a cero.\n");
                                continue;
                            }
                            if (cantidadVenta > producto.Stock)
                            {
                                Console.WriteLine($"\nStock insuficiente. Stock disponible: {producto.Stock}\n");
                                continue;
                            }
                            break;
                        }

                        bool ventaExitosa = actual.VenderProducto(codigoVenta, cantidadVenta);
                        if (ventaExitosa)
                        {
                            Console.WriteLine("\nVenta finalizada correctamente.");
                        }
                        Pausar();
                        break;

                    case "4":
                        actual = SeleccionarSucursal(centro, norte);
                        CargarProductosDesdeBD(actual); 
                        break;

                    case "5":
                        Console.Clear();
                        Console.WriteLine("Saliendo del sistema...");
                        salir = true;
                        break;

                    default:
                        Console.WriteLine("\nOpción no válida.");
                        Pausar();
                        break;
                }
            }
        }
    }
}