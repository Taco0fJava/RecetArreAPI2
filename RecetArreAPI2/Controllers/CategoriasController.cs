using AutoMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecetArreAPI2.Context;
using RecetArreAPI2.DTOs.Categorias;
using RecetArreAPI2.Models;

namespace RecetArreAPI2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriasController : ControllerBase
    {
        private readonly ApplicationDbContext context;
        private readonly IMapper mapper;
        private readonly UserManager<ApplicationUser> userManager;

        public CategoriasController(
            ApplicationDbContext context,
            IMapper mapper,
            UserManager<ApplicationUser> userManager)
        {
            this.context = context;
            this.mapper = mapper;
            this.userManager = userManager;
        }

        // GET: api/categorias
        // GET: api/categorias
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CategoriaDto>>> GetCategorias()//traer todas las categorias, ordenadas por fecha de creación descendente
        {
            var categorias = await context.Categorias
                .OrderByDescending(c => c.CreadoUtc)
                .ToListAsync();

            return Ok(mapper.Map<List<CategoriaDto>>(categorias));
        }

        // GET: api/categorias/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<CategoriaDto>> GetCategoria(int id)
        {
            var categoria = await context.Categorias.FirstOrDefaultAsync(c => c.Id == id);

            if (categoria == null)
            {
                return NotFound(new { mensaje = "Categoría no encontrada" });// si no encuentra la categoría, devuelve un mensaje de error
            }

            return Ok(mapper.Map<CategoriaDto>(categoria));
        }

        // POST: api/categorias
        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<ActionResult<CategoriaDto>> CreateCategoria(CategoriaCreacionDto categoriaCreacionDto)
        {
            // Validar que el nombre no esté duplicado
            var existe = await context.Categorias
                .AnyAsync(c => c.Nombre.ToLower() == categoriaCreacionDto.Nombre.ToLower());

            if (existe)
            {
                return BadRequest(new { mensaje = "Ya existe una categoría con ese nombre" });
            }

            // Obtener el usuario autenticado
            var usuarioId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(usuarioId))
            {
                return Unauthorized(new { mensaje = "Usuario no autenticado" });
            }

            var categoria = mapper.Map<Categoria>(categoriaCreacionDto);//asignar la fecha de creación y el usuario que creó la categoría
            categoria.CreadoUtc = DateTime.UtcNow;//asignar el usuario que creó la categoría
            categoria.CreadoPorUsuarioId = usuarioId;//guarda el modelo en la base de datos

            context.Categorias.Add(categoria);      //guardar el modelo en la base de datos
            await context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCategoria), new { id = categoria.Id }, mapper.Map<CategoriaDto>(categoria));
        }

        // PUT: api/categorias/{id}
        [HttpPut("{id}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UpdateCategoria(int id, CategoriaModificacionDto categoriaModificacionDto)
        {//el action result es un tipo de retorno que permite devolver diferentes tipos de respuestas HTTP,
         //como Ok(), NotFound(), BadRequest(), etc. Esto es útil para indicar el resultado de la operación al cliente que consume la API.
         //el dto de modificación no incluye el id porque el id se obtiene de la ruta y no del cuerpo de
         //la solicitud. Esto es una práctica común en las APIs RESTful, ya que el id es un identificador único
         //que se utiliza para localizar el recurso que se va a modificar, y no es necesario incluirlo en el cuerpo
         //de la solicitud.
            var categoria = await context.Categorias.FirstOrDefaultAsync(c => c.Id == id);

            if (categoria == null)
            {
                return NotFound(new { mensaje = "Categoría no encontrada" });
            }

            // Validar que el nombre no esté duplicado (si cambió)
            if (!categoria.Nombre.Equals(categoriaModificacionDto.Nombre, StringComparison.OrdinalIgnoreCase))
            {
                var existe = await context.Categorias
                    .AnyAsync(c => c.Nombre.ToLower() == categoriaModificacionDto.Nombre.ToLower() && c.Id != id);

                if (existe)
                {
                    return BadRequest(new { mensaje = "Ya existe una categoría con ese nombre" });
                }
            }
            // Mapear los cambios del DTO a la entidad existente
            mapper.Map(categoriaModificacionDto, categoria);
            context.Categorias.Update(categoria);
            await context.SaveChangesAsync();
            // Devolver la categoría actualizada
            return Ok(new { mensaje = "Categoría actualizada exitosamente", data = mapper.Map<CategoriaDto>(categoria) });
        }

        // DELETE: api/categorias/{id}
        [HttpDelete("{id}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> DeleteCategoria(int id)
        {
            var categoria = await context.Categorias.FirstOrDefaultAsync(c => c.Id == id);

            if (categoria == null)
            {
                return NotFound(new { mensaje = "Categoría no encontrada" });
            }

            context.Categorias.Remove(categoria);
            await context.SaveChangesAsync();

            return Ok(new { mensaje = "Categoría eliminada exitosamente" });
        }
    }
}
