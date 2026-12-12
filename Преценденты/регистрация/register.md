![loan](../../images/register.png)

```plantuml

@startuml
title Прецедент: Регистрация читателя

autonumber

actor "Сотрудник библиотеки" as Employee
participant "LibraryFacade" as Facade
participant "MychennikStorage" as Storage
participant "Mychennik" as Reader

Employee -> Facade: RegisterMychennik(fullName, phone, email)

activate Facade

Facade -> Storage: Register(fullName, phone, email)

activate Storage

Storage -> Storage: Генерация уникального ID

Storage -> Reader: new Mychennik(id, fullName, phone, email)

activate Reader

Reader -> Reader: Установка Status = Active

Reader --> Storage: Созданный объект Mychennik

deactivate Reader

Storage -> Storage: Добавление в Dictionary

Storage --> Facade: Возвращение Mychennik

deactivate Storage

Facade --> Employee: Возвращение данных читателя

deactivate Facade

note right of Reader
  Новый читатель получает:
  - Уникальный ID
  - ФИО
  - Телефон
  - Email
  - Статус Active
end note

@enduml

@enduml
```