-- Vi que tem uma branch de seed, mas precisei fazer esse seed para validar os testes de integração de DoctorSchedule (que foi como eu peguei os erros
-- de DateOnly do Dapper e a conversão do Id string do Doctor.

-- Dados mínimos só para validar a query. 2026-08-18 é uma terça-feira.
INSERT INTO "Roles" ("Id","Name","CreatedAt","UpdatedAt") VALUES (1,'Doctor',now(),now())
  ON CONFLICT DO NOTHING;

INSERT INTO "Users" ("Id","Email","HashedPassword","RoleId","CreatedAt","UpdatedAt")
VALUES ('22222222-2222-2222-2222-222222222222','dra.teste@medora.dev','x',1,now(),now());

INSERT INTO "People" ("Id","UserId","FullName","BirthDate","Nationality","Sex","Race","Phone","CreatedAt","UpdatedAt")
VALUES ('33333333-3333-3333-3333-333333333333','22222222-2222-2222-2222-222222222222',
        'Dra. Teste','1985-04-10','Brasileira','Female','None','11999999999',now(),now());

INSERT INTO "Doctors" ("Id","PersonId","Status","CreatedAt","UpdatedAt")
VALUES ('11111111-1111-1111-1111-111111111111','33333333-3333-3333-3333-333333333333',1,now(),now());

-- Regra recorrente: toda terça 08:00-12:00, slots de 30min, presencial
INSERT INTO "DoctorSchedules"
  ("DoctorId","RuleType","Type","WeekDay","RecurrenceStartDate","RecurrenceEndDate",
   "StartTime","EndTime","SlotDurationMinutes","TimeZoneId","CreatedAt","UpdatedAt")
VALUES ('11111111-1111-1111-1111-111111111111','Available','InPerson',2,'2026-01-01',NULL,
        '08:00','12:00',30,'America/Sao_Paulo',now(),now());

-- Regra pontual no mesmo dia: 10:00-14:00, online (sobrepõe a recorrente das 10 às 12)
INSERT INTO "DoctorSchedules"
  ("DoctorId","RuleType","Type","SpecificDate","StartTime","EndTime","SlotDurationMinutes","TimeZoneId","CreatedAt","UpdatedAt")
VALUES ('11111111-1111-1111-1111-111111111111','Available','Online','2026-08-18',
        '10:00','14:00',30,'America/Sao_Paulo',now(),now());

-- Bloqueio 11:00-11:30
INSERT INTO "DoctorSchedules"
  ("DoctorId","RuleType","SpecificDate","StartTime","EndTime","TimeZoneId","CreatedAt","UpdatedAt")
VALUES ('11111111-1111-1111-1111-111111111111','Blocked','2026-08-18',
        '11:00','11:30','America/Sao_Paulo',now(),now());
