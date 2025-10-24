let selectedDrone = null;

function createOperationsTable() {
    const tableHTML = 
    `
        <section class="table-section">
            <h2>План операций дронов</h2>
            <div class="table-controls">
                <div class="drone-filter">
                    <span>Фильтр по дрону:</span>
                    <button class="filter-btn active" data-drone="all">Все дроны</button>
                    ${generateDroneFilterButtons()}
                </div>
                <div class="selected-drone-info">
                    <strong>Выбранный дрон:</strong> <span id="selected-drone-name">не выбран</span>
                </div>
            </div>
            <table class="operations-table">
                <thead>
                    <tr>
                        <th>Дрон</th>
                        <th>Операция</th>
                        <th>Плановое время</th>
                        <th>Заказы</th>
                        <th>Координаты начала</th>
                        <th>Координаты окончания</th>
                        <th>Вес (кг)</th>
                    </tr>
                </thead>
                <tbody id="operations-body"></tbody>
            </table>
        </section>
    `;
    return tableHTML;
}

function generateDroneFilterButtons() {
    if (!droneOperations || !droneOperations.length) return '';
    const drones = [...new Set(droneOperations.map(op => op.drone))].sort();
    return drones.map(drone => 
        `<button class="filter-btn" data-drone="${drone}">${drone}</button>`
    ).join('');
}

function updateTableBody(operations) {
    const tbody = document.getElementById('operations-body');
    if (!tbody) return;

    if (!operations || operations.length === 0) {
        tbody.innerHTML = '<tr><td colspan="7" class="no-data">Нет данных</td></tr>';
        return;
    }

    tbody.innerHTML = operations.map(op => `
        <tr>
            <td><strong>${op.drone}</strong></td>
            <td><span class="operation-type ${getOperationClass(op.operation)}">${op.operation}</span></td>
            <td>${op.startTime} - ${op.endTime}</td>
            <td class="orders-list">${op.orders.map(order => `<span>${order}</span>`).join('')}${op.orders.length === 0 ? '<em>нет</em>' : ''}</td>
            <td class="coordinates">${formatCoords(op.startCoords)}</td>
            <td class="coordinates">${formatCoords(op.endCoords)}</td>
            <td><span class="weight-badge">${op.weight} кг</span></td>
        </tr>
    `).join('');
}

function formatCoords(coords) {
    if (!coords || !Array.isArray(coords)) return 'N/A';
    return `${coords[0].toFixed(6)}, ${coords[1].toFixed(6)}`;
}

function getOperationClass(operation) {
    const classes = {
        'Взлёт': 'operation-takeoff',
        'Посадка': 'operation-landing', 
        'Полёт': 'operation-flight',
        'Зарядка': 'operation-charging'
    };
    return classes[operation] || '';
}

function filterOperationsByDrone(drone) {
    if (!droneOperations) return [];
    return drone === null ? droneOperations : droneOperations.filter(op => op.drone === drone);
}

function applyFilter(drone) {
    selectedDrone = drone === 'all' ? null : drone;
    const filteredOperations = filterOperationsByDrone(selectedDrone);
    updateTableBody(filteredOperations);
    updateSelectedDroneInfo();
    updateActiveFilterButtons();
}

function updateSelectedDroneInfo() {
    const element = document.getElementById('selected-drone-name');
    if (element) {
        if (selectedDrone) {
            element.textContent = selectedDrone;
            element.style.color = '#667eea';
        } else {
            element.textContent = 'не выбран';
            element.style.color = '#666';
        }
    }
}

function updateActiveFilterButtons() {
    document.querySelectorAll('.filter-btn').forEach(btn => {
        const drone = btn.getAttribute('data-drone');
        btn.classList.toggle('active', (!selectedDrone && drone === 'all') || selectedDrone === drone);
    });
}

// Инициализация таблицы после загрузки данных
function initializeTable() {
    const tableContainer = document.getElementById('table-container');
    if (tableContainer) {
        tableContainer.innerHTML = createOperationsTable();
        
        // Обновляем таблицу данными
        updateTableBody(droneOperations);
        
        // Настраиваем обработчики событий
        document.querySelectorAll('.filter-btn').forEach(btn => {
            btn.addEventListener('click', function() {
                applyFilter(this.getAttribute('data-drone'));
            });
        });

        const droneSelect = document.getElementById('drone-select');
        if (droneSelect) {
            droneSelect.addEventListener('change', function(e) {
                const droneId = e.target.value;
                if (droneId) {
                    const droneName = `Дрон #${droneId}`;
                    applyFilter(droneName);
                    document.querySelector('.table-section')?.scrollIntoView({behavior: 'smooth'});
                } else {
                    applyFilter('all');
                }
            });
        }
    }
}

// Экспортируем функцию для вызова из data.js
window.initializeTable = initializeTable;
window.updateTableBody = updateTableBody;