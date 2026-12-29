[0003]. [Decision of programming language platform for Document Service REST API]

Date: 2026-06-13

## Status

Accepted

## Context

The following programming language platforms are considered for the Order Service REST API:

Ratings are qualitative rather than benchmark results: actual throughput and latency depend on workload, database access, serialization, deployment configuration, and implementation quality. “Popularity” reflects broad ecosystem adoption and availability of libraries and developers, not a measured market-share ranking.

| Language / platform      | Representative REST framework            | Performance potential                                                                                             | Popularity and ecosystem                                                                   | Code conciseness                                                                                                           | Maintainability                                                                                                                             |
| ------------------------ | ---------------------------------------- | ----------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------ | -------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------- |
| **C# / .NET**            | ASP.NET Core                             | **High** — efficient asynchronous I/O and strong performance for database-backed APIs                             | **High** — mature tooling, extensive libraries, and broad enterprise use                   | **High** — minimal APIs and framework conventions reduce boilerplate; controllers remain available for larger APIs         | **High** — static typing, strong IDE support, dependency injection, and a cohesive platform support long-lived services                     |
| **Java / JVM**           | Spring Boot (Spring MVC or WebFlux)      | **High** — mature JVM optimization; WebFlux supports reactive workloads where appropriate                         | **Very high** — large enterprise ecosystem, extensive libraries, and a deep developer pool | **Medium** — starters and annotations simplify setup, though application structure and configuration can be verbose        | **High** — mature conventions and tooling; the breadth of Spring requires consistent dependency and design choices                          |
| **TypeScript / Node.js** | NestJS (or Express)                      | **Medium–high** — well suited to I/O-bound APIs; CPU-heavy work may require worker processes or separate services | **High** — large npm ecosystem and strong adoption in web development                      | **High** — concise syntax; NestJS adds structure and conventions compared with minimal Express applications                | **Medium–high** — TypeScript improves safety; consistency depends on framework conventions, dependency discipline, and runtime validation   |
| **Go**                   | Gin (or the standard `net/http` package) | **High** — compiled runtime, low overhead, and efficient concurrency for network services                         | **High** — established cloud-native ecosystem and strong container-platform adoption       | **Medium** — compact syntax, but explicit error handling and fewer abstractions can require more lines                     | **High** — small language surface, fast builds, and straightforward deployment; large applications still need deliberate package boundaries |
| **Python**               | FastAPI (or Django REST Framework)       | **Medium** — productive for I/O-bound APIs; interpreter overhead can matter at high CPU or request loads          | **High** — extensive ecosystem and broad adoption, especially in data and automation work  | **Very high** — expressive syntax and FastAPI's type-driven API definitions enable concise services                        | **Medium–high** — readable code and type hints help; runtime typing and dependency changes benefit from strong tests and tooling            |
| **Rust**                 | Axum (or Actix Web)                      | **Very high** — compiled, memory-safe execution with low runtime overhead                                         | **Medium** — growing ecosystem, but a smaller pool of experienced service developers       | **Medium** — expressive once familiar, though ownership and type constraints can make initial implementation more involved | **High** — compiler-enforced guarantees aid correctness; development and onboarding may take longer for teams new to Rust                   |
| **PHP**                  | Laravel                                  | **Medium** — capable for conventional CRUD APIs; performance depends on runtime, workload, and deployment setup   | **High** — mature web ecosystem and widely available developers                            | **High** — productive conventions and expressive syntax reduce routine application code                                    | **High** — cohesive framework conventions help maintainability, provided framework upgrades and package dependencies are managed            |

For this system, the need of a better Object-Relational-Mapper (ORM) library, followed by a seamless integration of open-source messaging bus and enterprise & maintainable open-source web-socket library is warranted.

## Decision

It has been decided that platform programming language used for this REST API of which Model-View-Controller source code architecture is needed is Kotlin Programming. This is because at the end of the compilation of this REST API, it would be a result of WAR or JAR file depending on the hosting infrastructure.

The language is very concise as opposed to Java it's parent language where parts of the code or variables comes with functions such as `let { it -> }` which can be used to check the variables nullability, value transformation, chaining operations to contained to a local variable scope, `run { it -> }` to configure an object variable and executing it for a result, `apply { it -> }` to intialize or change the object's properties and etc.

The platform's programming language comes with the RabbitMQ's library called `org.springframework.boot:spring-boot-starter-rabbitmq` which is SpringBoot RabbitMQ. This allows to publish messages to RabbitMQ as the enterprise service bus which Order Service REST API can consume the message to be notified events of documents transaction (eg: document upload, delete, etc).

## Consequences

Although this REST API application is using the latest enterprise programming language, those who have experience in Java (either SpringBoot or Android Development) will have to explore the scope functions which is available in Kotlin as opposed to Java.

This alone is not a **stumbling block** for developers to learning the language, it is an upgrade to move to newer concised programming languages moving forward.
