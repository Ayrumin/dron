using UnityEngine; // базовая библиотека Unity
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem; // подключаю новую систему ввода Unity, если она активна в проекте
#endif

// Скрипт ручного управления дроном с клавиатуры:
// W/S — тангаж (вперёд/назад), A/D — крен (влево/вправо), Q/E — поворот, Space/Shift — газ, H — стабилизатор
[RequireComponent(typeof(Rigidbody))] // обязательно нужен Rigidbody для вращения через крутящий момент
public class DroneManualAttitude : MonoBehaviour
{
    [Header("Параметры рыскания (поворот Q/E)")] // настройки разворота вокруг вертикальной оси
    [SerializeField] private float yawAcceleration = 6.0f; // угловое ускорение поворота влево/вправо
    [SerializeField] private float yawDamping = 4.0f; // торможение поворота, чтобы дрон не крутился бесконечно

    [Header("Параметры акро-режима (при отключенном стабилизаторе)")] // настройки прямого ручного управления без выравнивания
    [SerializeField] private float acroPitchRate = 12.0f; // скорость наклона вперёд/назад в режиме без стабилизации
    [SerializeField] private float acroRollRate = 12.0f; // скорость крена влево/вправо в режиме без стабилизации

    [Header("Ссылки")] // ссылки на соседние скрипты этого же дрона
    [SerializeField] private DroneLift droneLift; // ссылка на скрипт подъёмной силы (передаю туда газ)
    [SerializeField] private DroneAutoLevel droneAutoLevel; // ссылка на скрипт стабилизатора (переключаю его и проверяю статус)

    private Rigidbody rb; // ссылка на физическое тело дрона

    public float PitchInput { get; private set; } // ввод тангажа (-1..+1), его читает DroneAutoLevel
    public float RollInput { get; private set; } // ввод крена (-1..+1), его тоже читает DroneAutoLevel
    public float YawInput { get; private set; } // ввод рыскания (-1..+1)
    public float ThrottleInput { get; private set; } // ввод газа (-1..+1)

    private void Awake() // инициализация ссылок при старте сцены
    {
        rb = GetComponent<Rigidbody>(); // беру Rigidbody с объекта дрона
        if (droneLift == null) droneLift = GetComponent<DroneLift>(); // если в инспекторе не указала, нахожу DroneLift сама
        if (droneAutoLevel == null) droneAutoLevel = GetComponent<DroneAutoLevel>(); // аналогично нахожу DroneAutoLevel
    }

    private void Update() // выполняется каждый кадр — тут лучше всего считывать нажатия клавиш
    {
        ReadInputs(); // вызываю свой метод чтения клавиатуры
    }

    private void ReadInputs() // считываю все нажатые кнопки и сохраняю в свойства
    {
        float pitch = 0f; // временная переменная для тангажа (W/S)
        float roll = 0f; // временная переменная для крена (A/D)
        float yaw = 0f; // временная переменная для поворота (Q/E)
        float throttle = 0f; // временная переменная для газа (Space/Shift)

#if ENABLE_INPUT_SYSTEM // блок для новой системы ввода Unity
        if (Keyboard.current != null) // проверяю, что клавиатура подключена
        {
            var kb = Keyboard.current; // сохраняю в короткую переменную для удобства
            if (kb.wKey.isPressed) pitch += 1f; // W — наклонить нос вперёд (+1)
            if (kb.sKey.isPressed) pitch -= 1f; // S — наклонить нос назад (-1)

            if (kb.aKey.isPressed) roll -= 1f; // A — крен влево (-1)
            if (kb.dKey.isPressed) roll += 1f; // D — крен вправо (+1)

            if (kb.qKey.isPressed) yaw -= 1f; // Q — поворот вокруг оси Y влево (-1)
            if (kb.eKey.isPressed) yaw += 1f; // E — поворот вокруг оси Y вправо (+1)

            if (kb.spaceKey.isPressed) throttle += 1f; // Space — газ вверх (+1)
            if (kb.leftShiftKey.isPressed || kb.cKey.isPressed) throttle -= 1f; // Shift или C — газ вниз (-1)

            // если в этом кадре нажали H — включаю или выключаю стабилизатор горизонта
            if (kb.hKey.wasPressedThisFrame && droneAutoLevel != null)
            {
                droneAutoLevel.ToggleStabilization(); // переключаю режим стабилизации
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER // запасной блок на случай старой системы ввода Input Manager
        if (pitch == 0f && roll == 0f && yaw == 0f && throttle == 0f) // читаю, только если новая система ничего не считала
        {
            if (Input.GetKey(KeyCode.W)) pitch += 1f; // W — вперёд
            if (Input.GetKey(KeyCode.S)) pitch -= 1f; // S — назад
            if (Input.GetKey(KeyCode.A)) roll -= 1f; // A — влево
            if (Input.GetKey(KeyCode.D)) roll += 1f; // D — вправо
            if (Input.GetKey(KeyCode.Q)) yaw -= 1f; // Q — поворот влево
            if (Input.GetKey(KeyCode.E)) yaw += 1f; // E — поворот вправо
            if (Input.GetKey(KeyCode.Space)) throttle += 1f; // Space — вверх
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.C)) throttle -= 1f; // Shift/C — вниз
            if (Input.GetKeyDown(KeyCode.H) && droneAutoLevel != null) // H — переключить стабилизатор
            {
                droneAutoLevel.ToggleStabilization(); // вызываю переключение
            }
        }
#endif

        PitchInput = pitch; // сохраняю итоговый ввод тангажа в свойство
        RollInput = roll; // сохраняю итоговый ввод крена
        YawInput = yaw; // сохраняю итоговый ввод рыскания
        ThrottleInput = throttle; // сохраняю итоговый ввод газа

        if (droneLift != null) // если скрипт подъёмной силы привязан
        {
            droneLift.ThrottleInput = ThrottleInput; // передаю ему текущее значение газа
        }
    }

    private void FixedUpdate() // физический шаг — здесь применяю крутящие моменты к Rigidbody
    {
        if (rb == null) return; // если Rigidbody нет — ничего не делаю

        // проверяю, включён ли сейчас стабилизатор горизонта
        bool isLeveling = droneAutoLevel != null && droneAutoLevel.IsStabilizationEnabled;

        // управляю рысканием (разворотом вокруг мировой оси вверх Vector3.up)
        if (Mathf.Abs(YawInput) > 0.01f) // если нажата Q или E
        {
            // кручу дрон вокруг вертикальной оси; ForceMode.Acceleration не зависит от массы
            rb.AddTorque(Vector3.up * (YawInput * yawAcceleration), ForceMode.Acceleration);
        }
        else // если Q и E отпущены
        {
            // выделяю только ту часть угловой скорости, которая крутит дрон вокруг вертикали
            Vector3 yawVel = Vector3.Project(rb.angularVelocity, Vector3.up);
            // прикладываю тормозящий момент в обратную сторону, чтобы разворот плавно остановился
            rb.AddTorque(-yawVel * yawDamping, ForceMode.Acceleration);
        }

        // если стабилизатор выключен (Acro-режим), сама кручу дрон по тангажу и крену напрямую
        if (!isLeveling)
        {
            Vector3 acroTorque = Vector3.zero; // заготовка вектора крутящего момента
            acroTorque += transform.right * (PitchInput * acroPitchRate); // тангаж: вращение вокруг локальной оси X (вправо)
            acroTorque += transform.forward * (-RollInput * acroRollRate); // крен: вращение вокруг оси Z (вперёд), минус для правильной стороны
            rb.AddTorque(acroTorque, ForceMode.Acceleration); // применяю крутящий момент к дрону
        }
    }
}
