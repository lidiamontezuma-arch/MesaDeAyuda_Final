namespace MesaDeAyudaBlazor.Models;

// CATEGORÍAS
public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public List<Ticket> Tickets { get; set; } = new();
}

// TÉCNICOS
public class Tecnico
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Especialidad { get; set; } = "";
    public bool Activo { get; set; } = true;
}

// TICKETS
public class Ticket
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public string Prioridad { get; set; } = "Media";
    public string Estado { get; set; } = "Abierto";

    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public DateTime? FechaCierre { get; set; }

    public int? TecnicoId { get; set; }
    public Tecnico? Tecnico { get; set; }

    public string? Resolucion { get; set; }

    public List<HistorialEstado> Historial { get; set; } = new();
    public List<ComentarioTicket> Comentarios { get; set; } = new();
}

// HISTORIAL DE ESTADOS
public class HistorialEstado
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string EstadoAnterior { get; set; } = "";
    public string EstadoNuevo { get; set; } = "";
    public DateTime FechaCambio { get; set; }
    public string Motivo { get; set; } = "";
}

// COMENTARIOS
public class ComentarioTicket
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string Comentario { get; set; } = "";
    public DateTime FechaComentario { get; set; }
}