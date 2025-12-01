using FellowTravelers.Core.DataAccess;
using FellowTravelers.Core.Entities;
using FellowTravelers.Core.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FellowTravelers.Core.Services
{
    /// <summary>
    /// Логика работы с задачами
    /// </summary>
    internal class ToDoService : IToDoService
    {
        
        private IToDoRepository _toDoRepository;

        /// <summary>
        /// Заданное максимальное количество задач
        /// </summary>
        public int TaskCountLimit { get; set; } = 100;
        /// <summary>
        /// Минимально допустимое количество задач
        /// </summary>
        public int MinTaskCountLimit { get; } = 1;
        /// <summary>
        /// Максимально допустимое количество задач
        /// </summary>
        public int MaxTaskCountLimit { get; } = 100;
        /// <summary>
        /// Заданная максимальная длина строки описания задачи
        /// </summary>
        public int TaskLengthLimit { get; set; } = 100;
        /// <summary>
        /// Минимально допустимая длина строки описания задачи
        /// </summary>
        public int MinTaskLengthLimit { get; } = 1;
        /// <summary>
        /// Максимально допустимая длина строки описания задачи
        /// </summary>
        public int MaxTaskLengthLimit { get; } = 100;

        public ToDoService(IToDoRepository toDoRepository) 
        {
            _toDoRepository = toDoRepository;
        }

        public async Task<IReadOnlyList<ToDoItem>> GetActiveByUserId(Guid userId, CancellationToken ct)
        {
            return await _toDoRepository.GetActiveByUserId(userId, ct);
        }

        public Task<IReadOnlyList<ToDoItem>> Find(ToDoUser user, string namePrefix, CancellationToken ct)
        {
            return _toDoRepository.Find(user.UserId, item => item.Name.StartsWith(namePrefix), ct);
        }

        public async Task<IReadOnlyList<ToDoItem>> GetAllByUserId(Guid userId, CancellationToken ct)
        {
            var list =  await _toDoRepository.GetAllByUserId(userId, ct);
            return list;
        }

        public async Task<ToDoItem> Add(ToDoUser user, string name, DateTime deadline, ToDoList? list, CancellationToken ct)
        {
            var listAll = await _toDoRepository.GetAllByUserId(user.UserId, ct);
            if (listAll.Count == TaskCountLimit) throw new TaskCountLimitException(TaskCountLimit);
            if (name.Length > TaskLengthLimit) throw new TaskLengthLimitException(name.Length, TaskLengthLimit);
            if (await _toDoRepository.ExistsByName(user.UserId, name, ct)) throw new DuplicateTaskException(name);

            var task = new ToDoItem
            {
                Id = Guid.NewGuid(),
                UserId = user.UserId,
                User = user,
                Name = name,
                CreatedAt = DateTime.UtcNow,
                State = ToDoItemState.Active,
                Deadline = deadline,
                ListId = list?.Id,
                List = list
            };

            await _toDoRepository.Add(task, ct);
            return task;
        }

        public async Task MarkAsCompleted(Guid id, CancellationToken ct)
        {
            var toDoItemById = await _toDoRepository.Get(id, ct);
            if (toDoItemById != null)
                await _toDoRepository.Update(toDoItemById, ct);
        }

        public Task Delete(Guid id, CancellationToken ct)
        {
            return _toDoRepository.Delete(id,ct);
        }
        //Только активные задачи(незавершенные)
        public async Task<IReadOnlyList<ToDoItem>> GetByUserIdAndList(Guid userId, Guid? listId, CancellationToken ct)
        {
            var allItems = await _toDoRepository.GetActiveByUserId(userId, ct);
            return allItems.Where(item => item.List?.Id == listId).ToList();
        }

        public async Task<ToDoItem?> Get(Guid toDoItemId, CancellationToken ct)
        {
            return await _toDoRepository.Get(toDoItemId, ct);
        }
    }
}
