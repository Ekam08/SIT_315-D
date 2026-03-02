volatile bool pinChangeFlag = false;
volatile bool timerFlag = false;
volatile byte lastPortBState;

bool systemArmed = true;
bool alarmState = false;

const int BUTTON = 8;       
const int ULTRASONIC = 9;   
const int PIR = 10;         

const int ALARM_LED = 6;
const int STATUS_LED = 5;

void setup()
{
  Serial.begin(9600);

  pinMode(BUTTON, INPUT_PULLUP);
  pinMode(PIR, INPUT);
  pinMode(ULTRASONIC, INPUT);

  pinMode(ALARM_LED, OUTPUT);
  pinMode(STATUS_LED, OUTPUT);

  lastPortBState = PINB;

  
  PCICR |= (1 << PCIE0);   

  PCMSK0 |= (1 << PCINT0); 
  PCMSK0 |= (1 << PCINT1); 
  PCMSK0 |= (1 << PCINT2); 

 
  noInterrupts();

  TCCR1A = 0;
  TCCR1B = 0;

  OCR1A = 15624;                 
  TCCR1B |= (1 << WGM12);       
  TCCR1B |= (1 << CS12) | (1 << CS10); 
  TIMSK1 |= (1 << OCIE1A);      
  interrupts();

  Serial.println("System Ready");
}

void loop()
{
  handlePinChange();
  handleTimer();
  updateSystem();
}


void handlePinChange()
{
  if (!pinChangeFlag)
    return;

  pinChangeFlag = false;

  byte currentState = PINB;
  byte changedBits = currentState ^ lastPortBState;

  // BUTTON (D8 / PB0)
  if (changedBits & (1 << PB0))
  {
    if (!(currentState & (1 << PB0)))  
      systemArmed = !systemArmed;

      if (systemArmed)
        Serial.println("System ARMED");
      else
        Serial.println("System DISARMED");
    }
  }

 
  if (changedBits & (1 << PB2))
  {
    Serial.println("PIR Pin Change Detected (PCI)");
  }

  
  if (changedBits & (1 << PB1))
  {
    Serial.println("Ultrasonic Pin Change Detected (PCI)");
  }

  lastPortBState = currentState;
}


bool ultrasonicDetected()
{
  pinMode(ULTRASONIC, OUTPUT);
  digitalWrite(ULTRASONIC, LOW);
  delayMicroseconds(2);

  digitalWrite(ULTRASONIC, HIGH);
  delayMicroseconds(10);
  digitalWrite(ULTRASONIC, LOW);

  pinMode(ULTRASONIC, INPUT);

  long duration = pulseIn(ULTRASONIC, HIGH, 20000);
  long distance = duration * 0.034 / 2;

  if (distance > 0 && distance < 20)
  {
    Serial.println("Object detected (Ultrasonic)");
    return true;
  }

  return false;
}

void updateSystem()
{
  if (!systemArmed)
  {
    alarmState = false;
  }
  else
  {
    bool pirActive = digitalRead(PIR);
    bool ultrasonicActive = ultrasonicDetected();

    if (pirActive)
      Serial.println("Motion detected (PIR)");

    alarmState = pirActive || ultrasonicActive;
  }

  digitalWrite(ALARM_LED, alarmState ? HIGH : LOW);
}


void handleTimer()
{
  if (!timerFlag)
    return;

  timerFlag = false;

  digitalWrite(STATUS_LED, !digitalRead(STATUS_LED));
  Serial.println("Timer Tick (1s)");
}


ISR(PCINT0_vect)
{
  pinChangeFlag = true;   
}

ISR(TIMER1_COMPA_vect)
{
  timerFlag = true;      
}