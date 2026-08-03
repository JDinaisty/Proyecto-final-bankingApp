using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using AutoMapper;
using Core.Application.Interfaces.Generics;
using Core.Domain.Entities;

namespace Core.Application.Services.Generics
{
    /// <summary>
    /// Implementación base para los servicios de la aplicación.
    /// Resuelve las operaciones CRUD estándar usando inyección de dependencias y AutoMapper.
    /// </summary>
    public class GenericService<TEntity, TModel, TResult, TResponse>
        : IGenericWriteService<TModel, TResponse>, IGenericReadService<TResult>
        where TEntity : BaseEntity
        where TModel : WriteDto
        where TResult : ReadDto
    {
        protected readonly IGenericReadRepository<TEntity> _readRepo;
        protected readonly IGenericWriteRepository<TEntity> _writeRepo;
        protected readonly IMapper _mapper;

        public GenericService(
            IGenericReadRepository<TEntity> readRepo,
            IGenericWriteRepository<TEntity> writeRepo,
            IMapper mapper)
        {
            _readRepo = readRepo;
            _writeRepo = writeRepo;
            _mapper = mapper;
        }

        // ==========================================
        //  IMPLEMENTACIÓN DE LECTURA (IGenericReadService)
        // ==========================================

        public virtual async Task<IReadOnlyList<TResult>> GetAllAsync()
        {
            // 1. Buscamos todas las entidades
            // (Pasamos 'null' porque queremos traer todo sin filtros)
            var entities = await _readRepo.GetAllAsync(null);

            // 2. Transformamos las Entidades al DTO de lectura
            return _mapper.Map<IReadOnlyList<TResult>>(entities);
        }

        public virtual async Task<TResult?> GetByIdAsync(Guid id)
        {
            // 1. Buscamos la entidad específica por su Id
            var entity = await _readRepo.GetFirstOrDefaultAsync(e => e.Id == id);

            if (entity == null)
            {
                return null;
            }

            // 2. Retornamos el DTO de lectura mapeado
            return _mapper.Map<TResult>(entity);
        }

        // ==========================================
        //  IMPLEMENTACIÓN DE ESCRITURA (IGenericWriteService)
        // ==========================================

        public virtual async Task<TResponse> CreateAsync(TModel dto)
        {
            // Transformamos el DTO de entrada en Entidad del Dominio
            var entity = _mapper.Map<TEntity>(dto);

            // Guardamos en la base de datos usando el repo de escritura
            await _writeRepo.CreateAsync(entity);

            // Retornamos la respuesta (El repo asincrónicamente llenará el Id de la entidad)
            return _mapper.Map<TResponse>(entity);
        }

        public virtual async Task<TResponse> UpdateAsync(Guid id, TModel dto)
        {
            // alidamos que el registro exista antes de intentar actualizarlo
            var existingEntity = await _readRepo.GetFirstOrDefaultAsync(e => e.Id == id);

            if (existingEntity == null)
            {
                throw new Exception($"El registro con id {id} no existe en el sistema.");
            }

            // Usamos el Action<T> del repositorio para aplicar los cambios del DTO a la entidad
            await _writeRepo.UpdateAsync(id, entityToUpdate =>
            {
                // AutoMapper se encarga de vaciar los datos de 'dto' dentro de 'entityToUpdate'
                _mapper.Map(dto, entityToUpdate);
            });

            var updatedEntity = await _readRepo.GetFirstOrDefaultAsync(e => e.Id == id);
            return _mapper.Map<TResponse>(updatedEntity);
        }
    }
}