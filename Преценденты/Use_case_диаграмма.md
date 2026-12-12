

![usecase](../images/usecase.png)



```plantuml
@startuml
left to right direction
skinparam packageStyle rectangle
skinparam actorStyle awesome
skinparam shadowing false
skinparam backgroundColor white
skinparam usecase {
  BackgroundColor #F7F9FC
  BorderColor #34495E
  ArrowColor #34495E
}

actor "Читатель" as Reader
actor "Библиотекарь" as Librarian
actor "Администратор" as Admin

rectangle "Информационная система библиотеки" {
  usecase "Поиск книг\nв каталоге" as Search
  usecase "Бронирование\nкниги" as Reserve
  usecase "Выдача\nкниги" as Issue
  usecase "Возврат\nкниги" as Return
  usecase "Управление\nбиблиотечным фондом" as Manage
  usecase "Добавление книги\nи экземпляров" as AddBook
  usecase "Добавление экземпляра\nк существующей книге" as AddCopy
  usecase "Списание\nэкземпляра" as WriteOff
}

Reader --> Search
Reader --> Reserve
Librarian --> Search
Librarian --> Issue
Librarian --> Return
Admin --> Manage

Manage .> AddBook : <<include>>
Manage .> AddCopy : <<include>>
Manage .> WriteOff : <<include>>

note bottom of Manage
Управление фондом включает три операции:
добавление новой записи, регистрацию экземпляров
и списание экземпляра.
end note

note "Уведомления программы:\n\n• Результат бронирования\n• Результат выдачи книги\n• Информация о возврате\n• Изменение статуса бронирования" as Notifications

Reserve .. Notifications
Issue .. Notifications
Return .. Notifications
@enduml
```

