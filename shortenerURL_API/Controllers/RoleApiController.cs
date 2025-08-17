using Microsoft.AspNetCore.Mvc;
using shortenerURL_vibing.Models;
using shortenerURL_vibing.Services;

namespace shortenerURL_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoleApiController : ControllerBase
    {
        private readonly IUserService _userService;

        public RoleApiController(IUserService userService)
        {
            _userService = userService;
        }

        /*
         * Role management endpoints for system administration
         * Handles CRUD operations for roles and permissions
         * Supports role assignment and method type configuration
         * Provides validation and error handling for role operations
         */

        // GET: api/RoleApi
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Role>>> GetRoles()
        {
            try
            {
                var roles = await _userService.GetAllRolesAsync();
                return Ok(roles);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // GET: api/RoleApi/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Role>> GetRole(Guid id)
        {
            try
            {
                var role = await _userService.GetRoleByIdAsync(id);
                if (role == null)
                {
                    return NotFound(new { error = "Role not found" });
                }

                return Ok(role);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // GET: api/RoleApi/name/{name}
        [HttpGet("name/{name}")]
        public async Task<ActionResult<Role>> GetRoleByName(string name)
        {
            try
            {
                var role = await _userService.GetRoleByNameAsync(name);
                if (role == null)
                {
                    return NotFound(new { error = "Role not found" });
                }

                return Ok(role);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // POST: api/RoleApi
        [HttpPost]
        public async Task<ActionResult<Role>> CreateRole([FromBody] Role role)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Check if role name is unique
                var existingRole = await _userService.GetRoleByNameAsync(role.Name);
                if (existingRole != null)
                {
                    return BadRequest(new { error = "Role name already exists" });
                }

                var createdRole = await _userService.CreateRoleAsync(role);
                return CreatedAtAction(nameof(GetRole), new { id = createdRole.Id }, createdRole);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // PUT: api/RoleApi/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRole(Guid id, [FromBody] Role role)
        {
            try
            {
                if (id != role.Id)
                {
                    return BadRequest(new { error = "ID mismatch" });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Check if role name is unique (excluding current role)
                var existingRoleWithName = await _userService.GetRoleByNameAsync(role.Name);
                if (existingRoleWithName != null && existingRoleWithName.Id != id)
                {
                    return BadRequest(new { error = "Role name already exists" });
                }

                var updatedRole = await _userService.UpdateRoleAsync(role);
                if (updatedRole == null)
                {
                    return NotFound(new { error = "Role not found" });
                }

                return Ok(updatedRole);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // DELETE: api/RoleApi/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRole(Guid id)
        {
            try
            {
                var result = await _userService.DeleteRoleAsync(id);
                if (!result)
                {
                    return NotFound(new { error = "Role not found" });
                }

                return Ok(new { message = "Role deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }
    }
} 