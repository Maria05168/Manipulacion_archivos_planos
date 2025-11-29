/*
 * ============================================================================
 * PROGRAMA DE GESTIÓN DE PERSONAS CON ARCHIVOS PLANOS
 * ============================================================================

 */

using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

namespace GestionPersonas
{
    // =========================================================================
    // FASE 1: CLASES DE MODELO
    // =========================================================================
    
    /// <summary>
    /// Representa un usuario del sistema
    /// </summary>
    class Usuario
    {
        public string NombreUsuario { get; set; }
        public string Contrasena { get; set; }
        public bool Activo { get; set; }
        
        public Usuario(string nombreUsuario, string contrasena, bool activo)
        {
            NombreUsuario = nombreUsuario;
            Contrasena = contrasena;
            Activo = activo;
        }
        
        public override string ToString()
        {
            return $"{NombreUsuario},{Contrasena},{Activo.ToString().ToLower()}";
        }
    }
    
    /// <summary>
    /// Representa una persona en el sistema
    /// </summary>
    class Persona
    {
        public int Id { get; set; }
        public string Nombres { get; set; }
        public string Apellidos { get; set; }
        public string Telefono { get; set; }
        public string Ciudad { get; set; }
        public decimal Saldo { get; set; }
        
        public Persona(int id, string nombres, string apellidos, string telefono, string ciudad, decimal saldo)
        {
            Id = id;
            Nombres = nombres;
            Apellidos = apellidos;
            Telefono = telefono;
            Ciudad = ciudad;
            Saldo = saldo;
        }
        
        public override string ToString()
        {
            return $"{Id},{Nombres},{Apellidos},{Telefono},{Ciudad},{Saldo.ToString("F2", CultureInfo.InvariantCulture)}";
        }
    }
    
    // =========================================================================
    // FASE 2: SISTEMA DE LOGGING
    // =========================================================================
    
    /// <summary>
    /// Clase estática para gestionar el registro de operaciones
    /// </summary>
    static class Logger
    {
        private static string rutaLog = "log.txt";
        private static string usuarioActual = "";
        
        public static void SetUsuarioActual(string usuario)
        {
            usuarioActual = usuario;
        }
        
        public static void RegistrarOperacion(string operacion, string detalle)
        {
            try
            {
                string fechaHora = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                string linea = $"[{fechaHora}][Usuario: {usuarioActual}][{operacion}] {detalle}";
                
                using (StreamWriter sw = new StreamWriter(rutaLog, true))
                {
                    sw.WriteLine(linea);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al escribir en el log: {ex.Message}");
            }
        }
        
        public static void RegistrarIntentoLogin(string usuario, bool exitoso, string motivo = "")
        {
            string fechaHora = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string estado = exitoso ? "EXITOSO" : "FALLIDO";
            string detalle = string.IsNullOrEmpty(motivo) ? "" : $" - {motivo}";
            string linea = $"[{fechaHora}][Usuario: {usuario}][LOGIN {estado}]{detalle}";
            
            try
            {
                using (StreamWriter sw = new StreamWriter(rutaLog, true))
                {
                    sw.WriteLine(linea);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al escribir en el log: {ex.Message}");
            }
        }
    }
    
    // =========================================================================
    // FASE 1: SISTEMA DE AUTENTICACIÓN
    // =========================================================================
    
    /// <summary>
    /// Gestiona la autenticación de usuarios
    /// </summary>
    class SistemaAutenticacion
    {
        private string rutaArchivo = "Users.txt";
        private List<Usuario> usuarios;
        private Dictionary<string, int> intentosFallidos;
        
        public SistemaAutenticacion()
        {
            usuarios = new List<Usuario>();
            intentosFallidos = new Dictionary<string, int>();
            CargarUsuarios();
        }
        
        private void CargarUsuarios()
        {
            try
            {
                if (File.Exists(rutaArchivo))
                {
                    string[] lineas = File.ReadAllLines(rutaArchivo);
                    foreach (string linea in lineas)
                    {
                        if (!string.IsNullOrWhiteSpace(linea))
                        {
                            string[] campos = linea.Split(',');
                            if (campos.Length >= 3)
                            {
                                string nombre = campos[0].Trim();
                                string contrasena = campos[1].Trim();
                                bool activo = campos[2].Trim().ToLower() == "true";
                                usuarios.Add(new Usuario(nombre, contrasena, activo));
                            }
                        }
                    }
                }
                else
                {
                    Console.WriteLine("ERROR: No se encontró el archivo Users.txt");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al cargar usuarios: {ex.Message}");
            }
        }
        
        private void GuardarUsuarios()
        {
            try
            {
                using (StreamWriter sw = new StreamWriter(rutaArchivo, false))
                {
                    foreach (Usuario u in usuarios)
                    {
                        sw.WriteLine(u.ToString());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al guardar usuarios: {ex.Message}");
            }
        }
        
        public void BloquearUsuario(string nombreUsuario)
        {
            Usuario usuario = usuarios.Find(u => u.NombreUsuario == nombreUsuario);
            if (usuario != null)
            {
                usuario.Activo = false;
                GuardarUsuarios();
                Logger.RegistrarIntentoLogin(nombreUsuario, false, "Usuario bloqueado por exceder intentos");
            }
        }
        
        public string Autenticar()
        {
            Console.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║     SISTEMA DE GESTIÓN DE PERSONAS - INICIO DE SESIÓN      ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            
            int intentosMaximos = 3;
            
            while (true)
            {
                Console.Write("Usuario: ");
                string nombreUsuario = Console.ReadLine()?.Trim() ?? "";
                
                Console.Write("Contraseña: ");
                string contrasena = LeerContrasena();
                Console.WriteLine();
                
                if (string.IsNullOrEmpty(nombreUsuario) || string.IsNullOrEmpty(contrasena))
                {
                    Console.WriteLine("\n⚠ Usuario y contraseña son requeridos.\n");
                    continue;
                }
                
                Usuario usuario = usuarios.Find(u => u.NombreUsuario == nombreUsuario);
                
                if (usuario == null)
                {
                    Console.WriteLine("\n✗ Usuario no encontrado.\n");
                    Logger.RegistrarIntentoLogin(nombreUsuario, false, "Usuario no existe");
                    continue;
                }
                
                if (!usuario.Activo)
                {
                    Console.WriteLine("\n✗ Usuario bloqueado. Contacte al administrador.\n");
                    Logger.RegistrarIntentoLogin(nombreUsuario, false, "Usuario bloqueado");
                    continue;
                }
                
                // Inicializar contador de intentos si no existe
                if (!intentosFallidos.ContainsKey(nombreUsuario))
                {
                    intentosFallidos[nombreUsuario] = 0;
                }
                
                if (usuario.Contrasena == contrasena)
                {
                    intentosFallidos[nombreUsuario] = 0;
                    Console.WriteLine($"\n✓ ¡Bienvenido {nombreUsuario}!\n");
                    Logger.RegistrarIntentoLogin(nombreUsuario, true);
                    Logger.SetUsuarioActual(nombreUsuario);
                    return nombreUsuario;
                }
                else
                {
                    intentosFallidos[nombreUsuario]++;
                    int intentosRestantes = intentosMaximos - intentosFallidos[nombreUsuario];
                    
                    if (intentosRestantes <= 0)
                    {
                        BloquearUsuario(nombreUsuario);
                        Console.WriteLine($"\n✗ Usuario bloqueado por exceder el número de intentos permitidos.\n");
                        intentosFallidos[nombreUsuario] = 0;
                    }
                    else
                    {
                        Console.WriteLine($"\n✗ Contraseña incorrecta. Intentos restantes: {intentosRestantes}\n");
                        Logger.RegistrarIntentoLogin(nombreUsuario, false, $"Contraseña incorrecta - Intento {intentosFallidos[nombreUsuario]} de {intentosMaximos}");
                    }
                }
            }
        }
        
        private string LeerContrasena()
        {
            string contrasena = "";
            ConsoleKeyInfo tecla;
            
            do
            {
                tecla = Console.ReadKey(true);
                
                if (tecla.Key != ConsoleKey.Backspace && tecla.Key != ConsoleKey.Enter)
                {
                    contrasena += tecla.KeyChar;
                    Console.Write("*");
                }
                else if (tecla.Key == ConsoleKey.Backspace && contrasena.Length > 0)
                {
                    contrasena = contrasena.Substring(0, contrasena.Length - 1);
                    Console.Write("\b \b");
                }
            }
            while (tecla.Key != ConsoleKey.Enter);
            
            return contrasena;
        }
    }
    
    // =========================================================================
    // FASES 3-6: GESTIÓN DE PERSONAS
    // =========================================================================
    
    /// <summary>
    /// Gestiona las operaciones CRUD de personas
    /// </summary>
    class GestorPersonas
    {
        private string rutaArchivo = "personas.txt";
        private List<Persona> personas;
        
        public GestorPersonas()
        {
            personas = new List<Persona>();
            CargarPersonas();
        }
        
        private void CargarPersonas()
        {
            try
            {
                if (File.Exists(rutaArchivo))
                {
                    string[] lineas = File.ReadAllLines(rutaArchivo);
                    foreach (string linea in lineas)
                    {
                        if (!string.IsNullOrWhiteSpace(linea))
                        {
                            string[] campos = linea.Split(',');
                            if (campos.Length >= 6)
                            {
                                int id = int.Parse(campos[0].Trim());
                                string nombres = campos[1].Trim();
                                string apellidos = campos[2].Trim();
                                string telefono = campos[3].Trim();
                                string ciudad = campos[4].Trim();
                                decimal saldo = decimal.Parse(campos[5].Trim(), CultureInfo.InvariantCulture);
                                personas.Add(new Persona(id, nombres, apellidos, telefono, ciudad, saldo));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al cargar personas: {ex.Message}");
            }
        }
        
        private void GuardarPersonas()
        {
            try
            {
                using (StreamWriter sw = new StreamWriter(rutaArchivo, false))
                {
                    foreach (Persona p in personas)
                    {
                        sw.WriteLine(p.ToString());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al guardar personas: {ex.Message}");
            }
        }
        
        // =====================================================================
        // FASE 3: VALIDACIONES
        // =====================================================================
        
        private bool ValidarIdUnico(int id)
        {
            return !personas.Exists(p => p.Id == id);
        }
        
        private bool ValidarNombreApellido(string valor)
        {
            return !string.IsNullOrWhiteSpace(valor) && valor.Length >= 2;
        }
        
        private bool ValidarTelefono(string telefono)
        {
            if (string.IsNullOrWhiteSpace(telefono))
                return false;
            
            // Validar que tenga 10 dígitos y solo números
            string telefonoLimpio = telefono.Replace(" ", "").Replace("-", "");
            return telefonoLimpio.Length == 10 && telefonoLimpio.All(char.IsDigit);
        }
        
        private bool ValidarSaldo(string saldoStr, out decimal saldo)
        {
            saldo = 0;
            if (decimal.TryParse(saldoStr, NumberStyles.Any, CultureInfo.InvariantCulture, out saldo) ||
                decimal.TryParse(saldoStr, NumberStyles.Any, CultureInfo.CurrentCulture, out saldo))
            {
                return saldo >= 0;
            }
            return false;
        }
        
        private bool ValidarId(string idStr, out int id)
        {
            return int.TryParse(idStr, out id) && id > 0;
        }
        
        // =====================================================================
        // CREAR PERSONA
        // =====================================================================
        
        public void CrearPersona()
        {
            Console.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                    CREAR NUEVA PERSONA                      ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            
            // Validar ID
            int id;
            while (true)
            {
                Console.Write("ID (número único): ");
                string idStr = Console.ReadLine()?.Trim() ?? "";
                
                if (!ValidarId(idStr, out id))
                {
                    Console.WriteLine("⚠ El ID debe ser un número positivo.");
                    continue;
                }
                
                if (!ValidarIdUnico(id))
                {
                    Console.WriteLine("⚠ El ID ya existe. Ingrese un ID único.");
                    continue;
                }
                break;
            }
            
            // Validar Nombres
            string nombres;
            while (true)
            {
                Console.Write("Nombres: ");
                nombres = Console.ReadLine()?.Trim() ?? "";
                
                if (!ValidarNombreApellido(nombres))
                {
                    Console.WriteLine("⚠ Los nombres son obligatorios (mínimo 2 caracteres).");
                    continue;
                }
                break;
            }
            
            // Validar Apellidos
            string apellidos;
            while (true)
            {
                Console.Write("Apellidos: ");
                apellidos = Console.ReadLine()?.Trim() ?? "";
                
                if (!ValidarNombreApellido(apellidos))
                {
                    Console.WriteLine("⚠ Los apellidos son obligatorios (mínimo 2 caracteres).");
                    continue;
                }
                break;
            }
            
            // Validar Teléfono
            string telefono;
            while (true)
            {
                Console.Write("Teléfono (10 dígitos): ");
                telefono = Console.ReadLine()?.Trim() ?? "";
                
                if (!ValidarTelefono(telefono))
                {
                    Console.WriteLine("⚠ El teléfono debe tener exactamente 10 dígitos.");
                    continue;
                }
                break;
            }
            
            // Ciudad
            Console.Write("Ciudad: ");
            string ciudad = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(ciudad))
            {
                ciudad = "Sin Ciudad";
            }
            
            // Validar Saldo
            decimal saldo;
            while (true)
            {
                Console.Write("Saldo (número positivo): ");
                string saldoStr = Console.ReadLine()?.Trim() ?? "";
                
                if (!ValidarSaldo(saldoStr, out saldo))
                {
                    Console.WriteLine("⚠ El saldo debe ser un número positivo.");
                    continue;
                }
                break;
            }
            
            // Crear y guardar
            Persona nuevaPersona = new Persona(id, nombres, apellidos, telefono, ciudad, saldo);
            personas.Add(nuevaPersona);
            GuardarPersonas();
            
            Console.WriteLine("\n✓ Persona creada exitosamente.");
            Logger.RegistrarOperacion("CREAR", $"Nueva persona creada - ID: {id}, Nombre: {nombres} {apellidos}");
            
            Console.WriteLine("\nPresione cualquier tecla para continuar...");
            Console.ReadKey();
        }
        
        // =====================================================================
        // LISTAR PERSONAS
        // =====================================================================
        
        public void ListarPersonas()
        {
            Console.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                    LISTADO DE PERSONAS                      ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            
            if (personas.Count == 0)
            {
                Console.WriteLine("No hay personas registradas.");
            }
            else
            {
                Console.WriteLine($"{"ID",-5} {"Nombres",-15} {"Apellidos",-15} {"Teléfono",-12} {"Ciudad",-15} {"Saldo",12}");
                Console.WriteLine(new string('-', 80));
                
                foreach (Persona p in personas)
                {
                    Console.WriteLine($"{p.Id,-5} {p.Nombres,-15} {p.Apellidos,-15} {p.Telefono,-12} {p.Ciudad,-15} {p.Saldo,12:N2}");
                }
            }
            
            Logger.RegistrarOperacion("LISTAR", $"Consultó listado de personas - Total: {personas.Count}");
            
            Console.WriteLine("\nPresione cualquier tecla para continuar...");
            Console.ReadKey();
        }
        
        // =====================================================================
        // FASE 4: EDITAR PERSONA
        // =====================================================================
        
        public void EditarPersona()
        {
            Console.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                      EDITAR PERSONA                         ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            
            Console.Write("Ingrese el ID de la persona a editar: ");
            string idStr = Console.ReadLine()?.Trim() ?? "";
            
            int id;
            if (!ValidarId(idStr, out id))
            {
                Console.WriteLine("\n⚠ ID inválido.");
                Console.WriteLine("\nPresione cualquier tecla para continuar...");
                Console.ReadKey();
                return;
            }
            
            Persona persona = personas.Find(p => p.Id == id);
            
            if (persona == null)
            {
                Console.WriteLine($"\n⚠ No se encontró persona con ID: {id}");
                Logger.RegistrarOperacion("EDITAR", $"Intento fallido - ID no encontrado: {id}");
                Console.WriteLine("\nPresione cualquier tecla para continuar...");
                Console.ReadKey();
                return;
            }
            
            Console.WriteLine("\n--- Datos actuales ---");
            Console.WriteLine($"Nombres: {persona.Nombres}");
            Console.WriteLine($"Apellidos: {persona.Apellidos}");
            Console.WriteLine($"Teléfono: {persona.Telefono}");
            Console.WriteLine($"Ciudad: {persona.Ciudad}");
            Console.WriteLine($"Saldo: {persona.Saldo:N2}");
            Console.WriteLine("\n(Presione ENTER para mantener el valor actual)");
            Console.WriteLine(new string('-', 50));
            
            // Editar Nombres
            Console.Write($"Nuevos Nombres [{persona.Nombres}]: ");
            string nuevosNombres = Console.ReadLine()?.Trim() ?? "";
            if (!string.IsNullOrEmpty(nuevosNombres))
            {
                if (ValidarNombreApellido(nuevosNombres))
                {
                    persona.Nombres = nuevosNombres;
                }
                else
                {
                    Console.WriteLine("⚠ Nombres inválidos, se mantiene el valor anterior.");
                }
            }
            
            // Editar Apellidos
            Console.Write($"Nuevos Apellidos [{persona.Apellidos}]: ");
            string nuevosApellidos = Console.ReadLine()?.Trim() ?? "";
            if (!string.IsNullOrEmpty(nuevosApellidos))
            {
                if (ValidarNombreApellido(nuevosApellidos))
                {
                    persona.Apellidos = nuevosApellidos;
                }
                else
                {
                    Console.WriteLine("⚠ Apellidos inválidos, se mantiene el valor anterior.");
                }
            }
            
            // Editar Teléfono
            Console.Write($"Nuevo Teléfono [{persona.Telefono}]: ");
            string nuevoTelefono = Console.ReadLine()?.Trim() ?? "";
            if (!string.IsNullOrEmpty(nuevoTelefono))
            {
                if (ValidarTelefono(nuevoTelefono))
                {
                    persona.Telefono = nuevoTelefono;
                }
                else
                {
                    Console.WriteLine("⚠ Teléfono inválido, se mantiene el valor anterior.");
                }
            }
            
            // Editar Ciudad
            Console.Write($"Nueva Ciudad [{persona.Ciudad}]: ");
            string nuevaCiudad = Console.ReadLine()?.Trim() ?? "";
            if (!string.IsNullOrEmpty(nuevaCiudad))
            {
                persona.Ciudad = nuevaCiudad;
            }
            
            // Editar Saldo
            Console.Write($"Nuevo Saldo [{persona.Saldo:N2}]: ");
            string nuevoSaldoStr = Console.ReadLine()?.Trim() ?? "";
            if (!string.IsNullOrEmpty(nuevoSaldoStr))
            {
                decimal nuevoSaldo;
                if (ValidarSaldo(nuevoSaldoStr, out nuevoSaldo))
                {
                    persona.Saldo = nuevoSaldo;
                }
                else
                {
                    Console.WriteLine("⚠ Saldo inválido, se mantiene el valor anterior.");
                }
            }
            
            GuardarPersonas();
            Console.WriteLine("\n✓ Persona actualizada exitosamente.");
            Logger.RegistrarOperacion("EDITAR", $"Persona editada - ID: {id}, Nombre: {persona.Nombres} {persona.Apellidos}");
            
            Console.WriteLine("\nPresione cualquier tecla para continuar...");
            Console.ReadKey();
        }
        
        // =====================================================================
        // FASE 5: ELIMINAR PERSONA
        // =====================================================================
        
        public void EliminarPersona()
        {
            Console.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                     ELIMINAR PERSONA                        ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            
            Console.Write("Ingrese el ID de la persona a eliminar: ");
            string idStr = Console.ReadLine()?.Trim() ?? "";
            
            int id;
            if (!ValidarId(idStr, out id))
            {
                Console.WriteLine("\n⚠ ID inválido.");
                Console.WriteLine("\nPresione cualquier tecla para continuar...");
                Console.ReadKey();
                return;
            }
            
            Persona persona = personas.Find(p => p.Id == id);
            
            if (persona == null)
            {
                Console.WriteLine($"\n⚠ No se encontró persona con ID: {id}");
                Logger.RegistrarOperacion("ELIMINAR", $"Intento fallido - ID no encontrado: {id}");
                Console.WriteLine("\nPresione cualquier tecla para continuar...");
                Console.ReadKey();
                return;
            }
            
            Console.WriteLine("\n--- Datos de la persona a eliminar ---");
            Console.WriteLine($"ID: {persona.Id}");
            Console.WriteLine($"Nombres: {persona.Nombres}");
            Console.WriteLine($"Apellidos: {persona.Apellidos}");
            Console.WriteLine($"Teléfono: {persona.Telefono}");
            Console.WriteLine($"Ciudad: {persona.Ciudad}");
            Console.WriteLine($"Saldo: {persona.Saldo:N2}");
            Console.WriteLine(new string('-', 50));
            
            Console.Write("\n¿Está seguro que desea eliminar esta persona? (S/N): ");
            string confirmacion = Console.ReadLine()?.Trim().ToUpper() ?? "";
            
            if (confirmacion == "S" || confirmacion == "SI")
            {
                string nombreCompleto = $"{persona.Nombres} {persona.Apellidos}";
                personas.Remove(persona);
                GuardarPersonas();
                Console.WriteLine("\n✓ Persona eliminada exitosamente.");
                Logger.RegistrarOperacion("ELIMINAR", $"Persona eliminada - ID: {id}, Nombre: {nombreCompleto}");
            }
            else
            {
                Console.WriteLine("\n✗ Operación cancelada.");
                Logger.RegistrarOperacion("ELIMINAR", $"Eliminación cancelada por usuario - ID: {id}");
            }
            
            Console.WriteLine("\nPresione cualquier tecla para continuar...");
            Console.ReadKey();
        }
        
        // =====================================================================
        // FASE 6: INFORME CON SUBTOTALES POR CIUDAD
        // =====================================================================
        
        public void GenerarInformePorCiudad()
        {
            Console.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║              INFORME DE SALDOS POR CIUDAD                   ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            
            if (personas.Count == 0)
            {
                Console.WriteLine("No hay personas registradas.");
                Logger.RegistrarOperacion("INFORME", "Informe generado - Sin datos");
                Console.WriteLine("\nPresione cualquier tecla para continuar...");
                Console.ReadKey();
                return;
            }
            
            // Agrupar por ciudad
            var personasPorCiudad = personas
                .GroupBy(p => p.Ciudad)
                .OrderBy(g => g.Key);
            
            decimal totalGeneral = 0;
            
            foreach (var grupo in personasPorCiudad)
            {
                Console.WriteLine($"Ciudad: {grupo.Key}");
                Console.WriteLine($"{"ID",-5} {"Nombres",-15} {"Apellidos",-15} {"Saldo",15}");
                Console.WriteLine($"{"—",-5} {"—".PadRight(15, '—'),-15} {"—".PadRight(15, '—'),-15} {"—".PadRight(15, '—'),15}");
                
                decimal subtotalCiudad = 0;
                
                foreach (Persona p in grupo)
                {
                    Console.WriteLine($"{p.Id,-5} {p.Nombres,-15} {p.Apellidos,-15} {p.Saldo,15:N2}");
                    subtotalCiudad += p.Saldo;
                }
                
                Console.WriteLine($"{"",5} {"",15} {"Total: " + grupo.Key,-15} {"=======",15}");
                Console.WriteLine($"{"",5} {"",15} {"",15} {subtotalCiudad,15:N2}");
                Console.WriteLine();
                
                totalGeneral += subtotalCiudad;
            }
            
            Console.WriteLine(new string('=', 60));
            Console.WriteLine($"{"",5} {"",15} {"Total General:",15} {"=======",15}");
            Console.WriteLine($"{"",5} {"",15} {"",15} {totalGeneral,15:N2}");
            Console.WriteLine(new string('=', 60));
            
            Logger.RegistrarOperacion("INFORME", $"Informe por ciudad generado - Total General: {totalGeneral:N2}");
            
            Console.WriteLine("\nPresione cualquier tecla para continuar...");
            Console.ReadKey();
        }
        
        // =====================================================================
        // BUSCAR PERSONA
        // =====================================================================
        
        public void BuscarPersona()
        {
            Console.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                      BUSCAR PERSONA                         ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            
            Console.Write("Ingrese el ID de la persona a buscar: ");
            string idStr = Console.ReadLine()?.Trim() ?? "";
            
            int id;
            if (!ValidarId(idStr, out id))
            {
                Console.WriteLine("\n⚠ ID inválido.");
                Console.WriteLine("\nPresione cualquier tecla para continuar...");
                Console.ReadKey();
                return;
            }
            
            Persona persona = personas.Find(p => p.Id == id);
            
            if (persona == null)
            {
                Console.WriteLine($"\n⚠ No se encontró persona con ID: {id}");
                Logger.RegistrarOperacion("BUSCAR", $"Búsqueda sin resultados - ID: {id}");
            }
            else
            {
                Console.WriteLine("\n--- Datos de la persona ---");
                Console.WriteLine($"ID: {persona.Id}");
                Console.WriteLine($"Nombres: {persona.Nombres}");
                Console.WriteLine($"Apellidos: {persona.Apellidos}");
                Console.WriteLine($"Teléfono: {persona.Telefono}");
                Console.WriteLine($"Ciudad: {persona.Ciudad}");
                Console.WriteLine($"Saldo: {persona.Saldo:N2}");
                Logger.RegistrarOperacion("BUSCAR", $"Persona encontrada - ID: {id}, Nombre: {persona.Nombres} {persona.Apellidos}");
            }
            
            Console.WriteLine("\nPresione cualquier tecla para continuar...");
            Console.ReadKey();
        }
    }
    
    // =========================================================================
    // PROGRAMA PRINCIPAL
    // =========================================================================
    
    class Program
    {
        static void Main(string[] args)
        {
            // Configurar codificación para caracteres especiales
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            // FASE 1: Autenticación
            SistemaAutenticacion auth = new SistemaAutenticacion();
            string usuarioActual = auth.Autenticar();
            
            // FASE 2-6: Gestión de Personas
            GestorPersonas gestor = new GestorPersonas();
            
            bool continuar = true;
            
            while (continuar)
            {
                Console.Clear();
                Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
                Console.WriteLine("║           SISTEMA DE GESTIÓN DE PERSONAS                   ║");
                Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
                Console.WriteLine($"  Usuario: {usuarioActual}");
                Console.WriteLine(new string('─', 60));
                Console.WriteLine();
                Console.WriteLine("  1. Crear persona");
                Console.WriteLine("  2. Listar personas");
                Console.WriteLine("  3. Buscar persona");
                Console.WriteLine("  4. Editar persona");
                Console.WriteLine("  5. Eliminar persona");
                Console.WriteLine("  6. Informe por ciudad");
                Console.WriteLine("  7. Salir");
                Console.WriteLine();
                Console.Write("  Seleccione una opción: ");
                
                string opcion = Console.ReadLine()?.Trim() ?? "";
                
                switch (opcion)
                {
                    case "1":
                        gestor.CrearPersona();
                        break;
                    case "2":
                        gestor.ListarPersonas();
                        break;
                    case "3":
                        gestor.BuscarPersona();
                        break;
                    case "4":
                        gestor.EditarPersona();
                        break;
                    case "5":
                        gestor.EliminarPersona();
                        break;
                    case "6":
                        gestor.GenerarInformePorCiudad();
                        break;
                    case "7":
                        Logger.RegistrarOperacion("SALIR", "Usuario cerró sesión");
                        continuar = false;
                        Console.WriteLine("\n¡Hasta pronto!");
                        break;
                    default:
                        Console.WriteLine("\n⚠ Opción no válida. Presione cualquier tecla para continuar...");
                        Console.ReadKey();
                        break;
                }
            }
        }
    }
}
