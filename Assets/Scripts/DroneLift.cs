using UnityEngine; // подключаю базовую библиотеку Unity (Vector3, MonoBehaviour, Physics и т.д.)

// Скрипт подъёмной силы дрона: отвечает за висение, набор высоты и снижение
[RequireComponent(typeof(Rigidbody))] // обязательно нужен Rigidbody, чтобы прикладывать физическую силу
public class DroneLift : MonoBehaviour // класс компонента, вешается на объект дрона
{
    [Header("Настройки тяги")] // заголовок в инспекторе для удобства
    [Tooltip("Ускорение набора высоты при нажатии Space (м/с^2)")] // подсказка при наведении в инспекторе
    [SerializeField] private float climbAcceleration = 12.0f; // ускорение вверх при нажатии Space (м/с^2)

    [Tooltip("Ускорение снижения при нажатии Shift (м/с^2)")] // подсказка для снижения
    [SerializeField] private float descendAcceleration = 7.0f; // ускорение вниз при нажатии Shift/C (м/с^2)

    [Tooltip("Демпфирование вертикальной скорости для стабильного висения без ввода")] // подсказка для демпфера
    [SerializeField] private float verticalDamping = 3.0f; // сила торможения вертикальной скорости, чтобы дрон не болтало вверх-вниз

    private Rigidbody rb; // ссылка на физическое тело дрона
    private float throttleInput = 0f; // текущее значение газа: +1 вверх, -1 вниз, 0 не нажато

    public float ThrottleInput // свойство, через которое скрипт управления передаёт газ сюда
    {
        get => throttleInput; // возвращаю текущее значение газа
        set => throttleInput = Mathf.Clamp(value, -1f, 1f); // записываю газ и ограничиваю от -1 до 1, чтобы не вышло за пределы
    }

    public float CurrentThrust { get; private set; } // итоговая сила тяги в Ньютонах (можно читать извне, менять только тут)

    private void Awake() // срабатывает один раз при запуске сцены до Start
    {
        rb = GetComponent<Rigidbody>(); // нахожу и сохраняю компонент Rigidbody на этом же объекте дрона
    }

    private void FixedUpdate() // физический цикл (каждые 0.02 сек), здесь всегда считаем силы
    {
        if (rb == null) return; // на всякий случай проверка, если вдруг Rigidbody нет — выхожу

        float gravityMag = Mathf.Abs(Physics.gravity.y); // беру модуль ускорения свободного падения g (около 9.81)
        float mass = rb.mass; // беру массу дрона из Rigidbody (1.2 кг)

        // косинус угла наклона дрона к вертикали (скалярное произведение верха дрона и верха мира)
        // ограничиваю снизу 0.7, чтобы при сильном перевороте не поделить на 0 и тяга не улетела в бесконечность
        float tiltCos = Mathf.Max(0.7f, Vector3.Dot(transform.up, Vector3.up));

        // базовая тяга для висения: m * g / cos(угла)
        // делю на косинус, чтобы при наклоне вперёд вертикальная часть тяги оставалась равна m*g и дрон не проваливался вниз
        float baseHoverThrust = (mass * gravityMag) / tiltCos;

        float inputForce = 0f; // сюда запишу добавку силы от нажатия Space или Shift
        if (throttleInput > 0f) // если нажат газ вверх (Space)
        {
            inputForce = throttleInput * mass * climbAcceleration; // считаю силу подъёма по 2 закону Ньютона: F = m * a
        }
        else if (throttleInput < 0f) // если нажат спуск (Shift или C)
        {
            inputForce = throttleInput * mass * descendAcceleration; // уменьшаю тягу (сила отрицательная), дрон снижается
        }

        // получаю текущую вертикальную скорость дрона (в Unity 6 это linearVelocity, в старых — velocity)
#if UNITY_6000_0_OR_NEWER
        float verticalVelocity = rb.linearVelocity.y; // вертикальная скорость по оси Y (для Unity 6)
#else
        float verticalVelocity = rb.velocity.y; // вертикальная скорость по оси Y (для старых версий Unity)
#endif
        float dampForce = 0f; // сила вертикального торможения (демпфирования)
        if (Mathf.Abs(throttleInput) < 0.05f) // если клавиши газа сейчас отпущены
        {
            dampForce = -verticalVelocity * mass * verticalDamping; // толкаю против вертикальной скорости, чтобы дрон ровно висел на месте
        }

        // складываю все составляющие тяги; Mathf.Max(0f, ...) не даёт тяге стать отрицательной (винты дуют только вниз)
        float totalThrust = Mathf.Max(0f, baseHoverThrust + inputForce + dampForce);
        CurrentThrust = totalThrust; // сохраняю итоговую тягу в свойство

        // прикладываю силу тяги строго вдоль локальной оси вверх корпуса дрона (transform.up)
        rb.AddForce(transform.up * totalThrust, ForceMode.Force);
    }
}
