using MesaDeAyudaBlazor.Models;
using MySqlConnector;

namespace MesaDeAyudaBlazor.Services;

public class TicketService
{
    private readonly string _connectionString;

    public TicketService(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new Exception("No se encontró la cadena de conexión.");
    }

    private MySqlCommand Comando(
        MySqlConnection conn,
        string sql,
        params (string Nombre, object? Valor)[] parametros)
    {
        var cmd = new MySqlCommand(sql, conn);

        foreach (var p in parametros)
            cmd.Parameters.AddWithValue(p.Nombre, p.Valor ?? DBNull.Value);

        return cmd;
    }

    // ==========================================
    // GESTIÓN DE CATEGORÍAS
    // ==========================================

    public async Task<List<Categoria>> GetCategoriasAsync()
    {
        var lista = new List<Categoria>();

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn,
            "SELECT Id, Nombre FROM categorias ORDER BY Nombre");

        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            lista.Add(new Categoria
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1)
            });
        }

        return lista;
    }

    public async Task CrearCategoriaAsync(string nombre)
    {
        await GuardarCategoriaAsync(0, nombre);
    }

    public async Task ActualizarCategoriaAsync(int id, string nombre)
    {
        await GuardarCategoriaAsync(id, nombre);
    }

    private async Task GuardarCategoriaAsync(int id, string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new Exception("El nombre de la categoría es obligatorio.");

        nombre = nombre.Trim();

        if (nombre.Length > 100)
            throw new Exception("El nombre no puede superar 100 caracteres.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var verificar = Comando(conn, @"
            SELECT COUNT(*) FROM categorias
            WHERE Nombre = @nombre AND Id <> @id",
            ("@nombre", nombre), ("@id", id));

        if (Convert.ToInt32(await verificar.ExecuteScalarAsync()) > 0)
            throw new Exception("La categoría ya existe.");

        string sql = id == 0
            ? "INSERT INTO categorias (Nombre) VALUES (@nombre)"
            : "UPDATE categorias SET Nombre = @nombre WHERE Id = @id";

        using var cmd = Comando(conn, sql,
            ("@nombre", nombre), ("@id", id));

        if (await cmd.ExecuteNonQueryAsync() == 0)
            throw new Exception("No se pudo guardar la categoría.");
    }

    public async Task EliminarCategoriaAsync(int id)
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn, @"
            DELETE FROM categorias
            WHERE Id = @id
            AND NOT EXISTS (
                SELECT 1 FROM tickets
                WHERE CategoriaId = @id
            )", ("@id", id));

        if (await cmd.ExecuteNonQueryAsync() == 0)
            throw new Exception(
                "La categoría no existe o tiene tickets asociados.");
    }

    // ==========================================
    // GESTIÓN DE TÉCNICOS
    // ==========================================

    public async Task<List<Tecnico>> GetTecnicosAsync(
        bool soloActivos = false)
    {
        var lista = new List<Tecnico>();

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        string sql = "SELECT Id, Nombre, Especialidad, Activo FROM tecnicos";

        if (soloActivos)
            sql += " WHERE Activo = 1";

        sql += " ORDER BY Nombre";

        using var cmd = Comando(conn, sql);
        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            lista.Add(new Tecnico
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Especialidad = reader.GetString(2),
                Activo = reader.GetBoolean(3)
            });
        }

        return lista;
    }

    public async Task CrearTecnicoAsync(Tecnico t)
    {
        await GuardarTecnicoAsync(t, false);
    }

    public async Task ActualizarTecnicoAsync(Tecnico t)
    {
        await GuardarTecnicoAsync(t, true);
    }

    private async Task GuardarTecnicoAsync(Tecnico t, bool editar)
    {
        if (string.IsNullOrWhiteSpace(t.Nombre))
            throw new Exception("El nombre es obligatorio.");

        if (string.IsNullOrWhiteSpace(t.Especialidad))
            throw new Exception("La especialidad es obligatoria.");

        if (t.Nombre.Trim().Length > 100 ||
            t.Especialidad.Trim().Length > 100)
            throw new Exception("Máximo 100 caracteres por campo.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        string sql = editar
            ? @"UPDATE tecnicos
                SET Nombre = @nombre,
                    Especialidad = @especialidad,
                    Activo = @activo
                WHERE Id = @id"
            : @"INSERT INTO tecnicos
                (Nombre, Especialidad, Activo)
                VALUES (@nombre, @especialidad, @activo)";

        using var cmd = Comando(conn, sql,
            ("@nombre", t.Nombre.Trim()),
            ("@especialidad", t.Especialidad.Trim()),
            ("@activo", t.Activo),
            ("@id", t.Id));

        if (await cmd.ExecuteNonQueryAsync() == 0)
            throw new Exception("No se pudo guardar el técnico.");
    }

    public async Task CambiarEstadoTecnicoAsync(int id, bool activo)
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn, @"
            UPDATE tecnicos
            SET Activo = @activo
            WHERE Id = @id",
            ("@activo", activo), ("@id", id));

        if (await cmd.ExecuteNonQueryAsync() == 0)
            throw new Exception("No se encontró el técnico.");
    }

    // ==========================================
    // CONSULTA Y FILTROS DE TICKETS
    // ==========================================

    public async Task<List<Ticket>> GetTicketsAsync(
        string? estado,
        int? categoriaId,
        string? prioridad = null,
        int? tecnicoId = null)
    {
        var lista = new List<Ticket>();

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        string sql = @"
            SELECT t.Id, t.Titulo, t.Descripcion,
                   t.CategoriaId, c.Nombre,
                   t.Estado, t.FechaCreacion,
                   t.Prioridad, t.TecnicoId,
                   te.Nombre, te.Especialidad, te.Activo,
                   t.FechaCierre, t.Resolucion
            FROM tickets t
            LEFT JOIN categorias c ON c.Id = t.CategoriaId
            LEFT JOIN tecnicos te ON te.Id = t.TecnicoId
            WHERE 1 = 1";

        using var cmd = new MySqlCommand(sql, conn);

        if (!string.IsNullOrWhiteSpace(estado))
        {
            sql += " AND t.Estado = @estado";
            cmd.Parameters.AddWithValue("@estado", estado);
        }

        if (categoriaId.HasValue && categoriaId.Value > 0)
        {
            sql += " AND t.CategoriaId = @categoria";
            cmd.Parameters.AddWithValue("@categoria", categoriaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(prioridad))
        {
            sql += " AND t.Prioridad = @prioridad";
            cmd.Parameters.AddWithValue("@prioridad", prioridad);
        }

        if (tecnicoId.HasValue && tecnicoId.Value > 0)
        {
            sql += " AND t.TecnicoId = @tecnico";
            cmd.Parameters.AddWithValue("@tecnico", tecnicoId.Value);
        }

        sql += " ORDER BY t.Id DESC";
        cmd.CommandText = sql;

        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var t = new Ticket
            {
                Id = reader.GetInt32(0),
                Titulo = reader.GetString(1),
                Descripcion = reader.IsDBNull(2)
                    ? "" : reader.GetString(2),

                CategoriaId = reader.IsDBNull(3)
                    ? 0 : reader.GetInt32(3),

                Categoria = reader.IsDBNull(3) || reader.IsDBNull(4)
                    ? null
                    : new Categoria
                    {
                        Id = reader.GetInt32(3),
                        Nombre = reader.GetString(4)
                    },

                Estado = reader.IsDBNull(5)
                    ? "" : reader.GetString(5),

                FechaCreacion = reader.IsDBNull(6)
                    ? default : reader.GetDateTime(6),

                Prioridad = reader.GetString(7),

                TecnicoId = reader.IsDBNull(8)
                    ? null : reader.GetInt32(8),

                Tecnico = reader.IsDBNull(8) || reader.IsDBNull(9)
                    ? null
                    : new Tecnico
                    {
                        Id = reader.GetInt32(8),
                        Nombre = reader.GetString(9),
                        Especialidad = reader.GetString(10),
                        Activo = reader.GetBoolean(11)
                    },

                FechaCierre = reader.IsDBNull(12)
                    ? null : reader.GetDateTime(12),

                Resolucion = reader.IsDBNull(13)
                    ? null : reader.GetString(13)
            };

            lista.Add(t);
        }

        return lista;
    }

    // ==========================================
    // ESTADÍSTICAS
    // ==========================================

    public async Task<(int total, int abiertos, int cerrados)>
        GetCantidadesAsync()
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn, @"
            SELECT
                COUNT(*),
                COALESCE(SUM(Estado = 'Abierto'), 0),
                COALESCE(SUM(Estado = 'Cerrado'), 0)
            FROM tickets");

        using var reader = await cmd.ExecuteReaderAsync();

        await reader.ReadAsync();

        return (
            Convert.ToInt32(reader.GetValue(0)),
            Convert.ToInt32(reader.GetValue(1)),
            Convert.ToInt32(reader.GetValue(2))
        );
    }

    // ==========================================
    // VALIDACIONES
    // ==========================================

    private void ValidarTicket(Ticket t)
    {
        if (string.IsNullOrWhiteSpace(t.Titulo))
            throw new Exception("Debes escribir un título.");

        if (t.Titulo.Trim().Length > 200)
            throw new Exception("El título supera los 200 caracteres.");

        if (string.IsNullOrWhiteSpace(t.Descripcion))
            throw new Exception("Debes escribir una descripción.");

        if (t.CategoriaId <= 0)
            throw new Exception("Debes elegir una categoría.");

        if (t.Prioridad != "Alta" &&
            t.Prioridad != "Media" &&
            t.Prioridad != "Baja")
            throw new Exception("Selecciona una prioridad válida.");
    }

    // ==========================================
    // REGISTRAR TICKET
    // ==========================================

    public async Task CrearAsync(Ticket t)
    {
        ValidarTicket(t);

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn, @"
            INSERT INTO tickets
            (Titulo, Descripcion, CategoriaId, Prioridad,
             Estado, FechaCreacion)
            VALUES
            (@titulo, @descripcion, @categoria, @prioridad,
             'Abierto', NOW())",
            ("@titulo", t.Titulo.Trim()),
            ("@descripcion", t.Descripcion.Trim()),
            ("@categoria", t.CategoriaId),
            ("@prioridad", t.Prioridad));

        await cmd.ExecuteNonQueryAsync();

        t.Id = (int)cmd.LastInsertedId;
        t.Estado = "Abierto";
    }

    // ==========================================
    // EDITAR TICKET
    // ==========================================

    public async Task ActualizarAsync(Ticket t)
    {
        ValidarTicket(t);

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn, @"
            UPDATE tickets
            SET Titulo = @titulo,
                Descripcion = @descripcion,
                CategoriaId = @categoria,
                Prioridad = @prioridad
            WHERE Id = @id",
            ("@titulo", t.Titulo.Trim()),
            ("@descripcion", t.Descripcion.Trim()),
            ("@categoria", t.CategoriaId),
            ("@prioridad", t.Prioridad),
            ("@id", t.Id));

        if (await cmd.ExecuteNonQueryAsync() == 0)
            throw new Exception("No se encontró el ticket.");
    }

    // ==========================================
    // CONTROL DE ESTADO Y RESPONSABLE
    // ==========================================

    private async Task<(string Estado, int? TecnicoId)>
        ObtenerEstadoAsync(
            MySqlConnection conn,
            MySqlTransaction tx,
            int ticketId)
    {
        using var cmd = Comando(conn, @"
            SELECT Estado, TecnicoId
            FROM tickets
            WHERE Id = @id
            FOR UPDATE",
            ("@id", ticketId));

        cmd.Transaction = tx;

        using var reader = await cmd.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            throw new Exception("El ticket no existe.");

        return (
            reader.IsDBNull(0) ? "" : reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetInt32(1)
        );
    }

    private async Task<bool> TecnicoActivoAsync(
        MySqlConnection conn,
        MySqlTransaction tx,
        int tecnicoId)
    {
        using var cmd = Comando(conn, @"
            SELECT Activo FROM tecnicos
            WHERE Id = @id FOR UPDATE",
            ("@id", tecnicoId));

        cmd.Transaction = tx;

        var valor = await cmd.ExecuteScalarAsync();

        return valor != null &&
               valor != DBNull.Value &&
               Convert.ToBoolean(valor);
    }

    // ==========================================
    // ASIGNAR RESPONSABLE
    // ==========================================

    public async Task AsignarTecnicoAsync(
        int ticketId, int tecnicoId)
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = await conn.BeginTransactionAsync();

        var datos = await ObtenerEstadoAsync(conn, tx, ticketId);

        if (datos.Estado != "Abierto")
            throw new Exception("Solo puedes asignar tickets abiertos.");

        if (!await TecnicoActivoAsync(conn, tx, tecnicoId))
            throw new Exception("Debes seleccionar un técnico activo.");

        using var cmd = Comando(conn, @"
            UPDATE tickets
            SET TecnicoId = @tecnico
            WHERE Id = @id",
            ("@tecnico", tecnicoId),
            ("@id", ticketId));

        cmd.Transaction = tx;

        await cmd.ExecuteNonQueryAsync();
        await tx.CommitAsync();
    }

    // ==========================================
    // REGISTRAR HISTORIAL
    // ==========================================

    private async Task RegistrarHistorialAsync(
        MySqlConnection conn,
        MySqlTransaction tx,
        int ticketId,
        string anterior,
        string nuevo,
        string motivo)
    {
        using var cmd = Comando(conn, @"
            INSERT INTO historial_estados
            (TicketId, EstadoAnterior, EstadoNuevo, Motivo)
            VALUES (@ticket, @anterior, @nuevo, @motivo)",
            ("@ticket", ticketId),
            ("@anterior", anterior),
            ("@nuevo", nuevo),
            ("@motivo", motivo.Trim()));

        cmd.Transaction = tx;

        await cmd.ExecuteNonQueryAsync();
    }

    // ==========================================
    // CERRAR TICKET
    // ==========================================

    public async Task CerrarAsync(int ticketId, string resolucion)
    {
        if (string.IsNullOrWhiteSpace(resolucion))
            throw new Exception("Debes explicar cómo se resolvió el ticket.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = await conn.BeginTransactionAsync();

        var datos = await ObtenerEstadoAsync(conn, tx, ticketId);

        if (datos.Estado != "Abierto")
            throw new Exception("El ticket no está abierto.");

        if (!datos.TecnicoId.HasValue)
            throw new Exception("Debes asignar un técnico responsable.");

        if (!await TecnicoActivoAsync(conn, tx, datos.TecnicoId.Value))
            throw new Exception("El técnico responsable debe estar activo.");

        using var cmd = Comando(conn, @"
            UPDATE tickets
            SET Estado = 'Cerrado',
                FechaCierre = NOW(),
                Resolucion = @resolucion
            WHERE Id = @id",
            ("@resolucion", resolucion.Trim()),
            ("@id", ticketId));

        cmd.Transaction = tx;

        await cmd.ExecuteNonQueryAsync();

        await RegistrarHistorialAsync(
            conn, tx, ticketId,
            "Abierto", "Cerrado", resolucion);

        await tx.CommitAsync();
    }

    // ==========================================
    // REABRIR TICKET
    // ==========================================

    public async Task ReabrirAsync(int ticketId, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new Exception("Debes indicar el motivo de reapertura.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = await conn.BeginTransactionAsync();

        var datos = await ObtenerEstadoAsync(conn, tx, ticketId);

        if (datos.Estado != "Cerrado")
            throw new Exception("Solo puedes reabrir tickets cerrados.");

        using var cmd = Comando(conn, @"
            UPDATE tickets
            SET Estado = 'Abierto',
                FechaCierre = NULL,
                Resolucion = NULL
            WHERE Id = @id",
            ("@id", ticketId));

        cmd.Transaction = tx;

        await cmd.ExecuteNonQueryAsync();

        await RegistrarHistorialAsync(
            conn, tx, ticketId,
            "Cerrado", "Abierto", motivo);

        await tx.CommitAsync();
    }

    // ==========================================
    // CONSULTAR HISTORIAL
    // ==========================================

    public async Task<List<HistorialEstado>> GetHistorialAsync(
        int ticketId)
    {
        var lista = new List<HistorialEstado>();

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn, @"
            SELECT Id, TicketId, EstadoAnterior,
                   EstadoNuevo, FechaCambio, Motivo
            FROM historial_estados
            WHERE TicketId = @ticket
            ORDER BY FechaCambio DESC, Id DESC",
            ("@ticket", ticketId));

        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            lista.Add(new HistorialEstado
            {
                Id = reader.GetInt32(0),
                TicketId = reader.GetInt32(1),
                EstadoAnterior = reader.GetString(2),
                EstadoNuevo = reader.GetString(3),
                FechaCambio = reader.GetDateTime(4),
                Motivo = reader.GetString(5)
            });
        }

        return lista;
    }

    // ==========================================
    // AGREGAR COMENTARIOS
    // ==========================================

    public async Task AgregarComentarioAsync(
        int ticketId, string comentario)
    {
        if (string.IsNullOrWhiteSpace(comentario))
            throw new Exception("Debes escribir un comentario.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn, @"
            INSERT INTO comentarios
            (TicketId, Comentario)
            VALUES (@ticket, @comentario)",
            ("@ticket", ticketId),
            ("@comentario", comentario.Trim()));

        await cmd.ExecuteNonQueryAsync();
    }

    // ==========================================
    // CONSULTAR COMENTARIOS
    // ==========================================

    public async Task<List<ComentarioTicket>> GetComentariosAsync(
        int ticketId)
    {
        var lista = new List<ComentarioTicket>();

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = Comando(conn, @"
            SELECT Id, TicketId, Comentario, FechaComentario
            FROM comentarios
            WHERE TicketId = @ticket
            ORDER BY FechaComentario DESC, Id DESC",
            ("@ticket", ticketId));

        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            lista.Add(new ComentarioTicket
            {
                Id = reader.GetInt32(0),
                TicketId = reader.GetInt32(1),
                Comentario = reader.GetString(2),
                FechaComentario = reader.GetDateTime(3)
            });
        }

        return lista;
    }

    // ==========================================
    // ELIMINAR TICKET CON RESTRICCIONES
    // ==========================================

    public async Task EliminarAsync(int id)
    {
        if (id <= 0)
            throw new Exception("El ticket no es válido.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = await conn.BeginTransactionAsync();

        await ObtenerEstadoAsync(conn, tx, id);

        using var verificar = Comando(conn, @"
            SELECT
                (SELECT COUNT(*) FROM historial_estados
                 WHERE TicketId = @id)
                +
                (SELECT COUNT(*) FROM comentarios
                 WHERE TicketId = @id)",
            ("@id", id));

        verificar.Transaction = tx;

        int seguimiento = Convert.ToInt32(
            await verificar.ExecuteScalarAsync());

        if (seguimiento > 0)
            throw new Exception(
                "No puedes eliminar un ticket con historial o comentarios.");

        using var cmd = Comando(conn,
            "DELETE FROM tickets WHERE Id = @id",
            ("@id", id));

        cmd.Transaction = tx;

        await cmd.ExecuteNonQueryAsync();
        await tx.CommitAsync();
    }
}