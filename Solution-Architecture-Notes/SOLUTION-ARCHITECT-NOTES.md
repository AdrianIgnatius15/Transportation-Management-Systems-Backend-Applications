# TMS Solution Architecture and Technical Development Notes

## Purpose

This document captures the architecture research, proof-of-concept work, and practical engineering experience used while designing and developing the backend systems for the Transportation Management System (TMS).

## Backup and Replication

The development environment uses Docker for supporting infrastructure and some applications. The backend services have not yet been deployed to Kubernetes. Once their development and end-to-end integration are complete and validated, they can be deployed to Kubernetes to evaluate orchestration and operational readiness.

### 1. Keycloak (Identity Provider / SSO)

```cmd
:: 1. Copy the realm export file into the running container
docker cp .\realm-export.json keycloak:/tmp/realm-export.json

:: 2. Import the realm configuration inside the container
docker exec -it keycloak /opt/keycloak/bin/kc.sh import --file /tmp/realm-export.json

:: 3. Optional: Remove the temporary file from the container
docker exec -it keycloak rm /tmp/realm-export.json
```

The commands above import the exported realm configuration and the application's authentication and authorization settings for SSO logins. This allows developers and architects to replicate the setup across environments reliably.

### 2. Testing the Order Service from an Android Device

The Android app must be able to reach the Order Service over the network. The correct address depends on whether the app runs in an Android emulator or on a physical device:

- For the standard Android Studio emulator, use `http://10.0.2.2:5230` to reach port `5230` on the development computer.
- For a physical Android device, use the development computer's LAN IPv4 address, such as `http://192.168.1.25:5230`. The phone and computer must be connected to the same reachable network. Do not use `localhost` or `127.0.0.1` in the phone app; those addresses refer to the phone itself.

When running the API directly on the development computer, configure the development launch profile to listen on all network interfaces. For example:

```launchSettings.json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": false,
      "applicationUrl": "http://localhost:5230;http://0.0.0.0:5230",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

Binding to `0.0.0.0` allows connections addressed to the computer's network interfaces; it is a listen address, not the address to put in the Android app. Use the emulator or physical-device URL above. If the API runs in Docker instead, configure the application inside the container to listen on `0.0.0.0:5230` and publish the port to the host (for example, `5230:5230`). A `launchSettings.json` profile affects local `dotnet run`; it does not configure a containerized process.

Before testing from a physical device:

1. Start the API and confirm it responds locally on the development computer.
2. Find the computer's current LAN IPv4 address and configure the Android app's API base URL to use that address and port.
3. Allow inbound TCP traffic on port `5230` through the computer's firewall for the trusted development network.
4. Confirm the phone and computer can communicate over the same network; guest Wi-Fi, VPNs, or client isolation may prevent device-to-device connections.
5. If the app authenticates directly with Keycloak, make sure the phone can also reach the Keycloak endpoint used by the app and that the configured issuer/authority matches the issuer in the tokens. The current Compose file binds Keycloak to `127.0.0.1:8080`, which makes it host-only; that binding must be deliberately changed for LAN access, with appropriate firewall restrictions.

Android may also block cleartext HTTP depending on the app's target SDK and network security configuration. If HTTP is enabled for local testing, restrict that setting to the development build; otherwise, use HTTPS with a certificate trusted by the Android device.

This setup is intended for local development over a trusted network. Do not expose development services or credentials to an untrusted network or use this HTTP configuration in production.

### 3. Timescale Database Backup & Replicate

To replicate the data inside the database especially the actual data of this TMS system, heed the following instructions:

```sql
-- CHANGE THIS LINE (At the very bottom of your script):
ALTER TABLE ONLY tms."TrackingEvents" ADD CONSTRAINT "FK_TrackingEvents_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES tms."Orders"("Id") ON DELETE CASCADE;

-- TO THIS (Simply remove the word ONLY):
ALTER TABLE tms."TrackingEvents" ADD CONSTRAINT "FK_TrackingEvents_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES tms."Orders"("Id") ON DELETE CASCADE;
```

Removed the backup SQL files `ONLY` keyword in the SQL file in order for this file to be executed in the Docker image.

Re-push your fully synchronized script file back into the container's storage layer and stream it directly into your database client:

```pwsh
docker cp ./tms_backup_clean.sql postgres-timescale-database:/tmp/tms_backup_clean.sql
docker exec -it postgres-timescale-database psql -U tms -d tms -f /tmp/tms_backup_clean.sql
```

Then, finally convert the `TrackingEvents` table into a Hypertable with the Docker CLI command below:

```pwsh
docker exec -it postgres-timescale-database psql -U tms -d tms
```

Then in the interactive command itself, run the following SQL statement to turn it hypertable:

```sql
SELECT create_hypertable('tms."TrackingEvents"', 'Timestamp');
```

And to exit the interactive console in Docker CLI, just run the command below:

```pwsh
\q
```

## Building Images of Applications Like ISO files

### 1. Order Service REST API

Docker images are like ISO files which contains the needed build binaries which will then run in a light-weighted way. The physical servers that runs these images normally "virtualizes" it's physical CPU, RAM and memory. To containerize Order Service REST API, here's the Dockerfile code snippet:

```Dockerfile
# First stage: Build & Publish the App
# Use the SDK image to compile the project code
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build-env
WORKDIR /app

# Expose HTTP & HTTPS port
EXPOSE 5230
EXPOSE 5231

# Copy the .csproj and restore dependencies (install libraries)
COPY *.csproj ./
RUN dotnet restore

# Copy everything else and build the release
COPY . ./
RUN dotnet publish -c Release -o out

# Stage 2: Runtime
# Use the small ASP.NET Core runtime image to run the production compiled code
## This stage becomes your final image, not the first stage as it's abandoned when it has completed.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Copy the build artifacts from the previous stage
COPY --from=build-env /app/out .

# Start the application
ENTRYPOINT [ "dotnet", "Transport-Management-Systems-Portal-Order-Service-REST-API.dll" ]
```

And the commands in order to build and run:

```pwsh
docker build --tag <docker-username>/<whatever-your-application-name-you-wish-to-name> .
```

**\*Important**: the `.` represents the current directory of which the Dockerfile is and the Docker command prompts to run.

## Event-Driven Architecture & Development

This project also proves the need and it's implementation of event-driven architecture. In this scenario, the business case of this project is as of below:

      ```txt
      As user (typically the sales admin or the customer), logs in and creates an order that typically contains one to many amount of shipments
      and each shipments has one to many amount of pieces. Each pieces contains the description & volumetric information.

      After creation, the order is in the state of "CREATED". A driver/deliver logs into a mobile app and picks the order that he/she wants to
      fulfil. After choosing or accepting the order shipment, he/she begins the navigation and heads to the destination from the origin of the order shipment. Each milestone (in this case, the specific status of the shipment is push down as status of the state "PICKUP", "DELIVERED") into a enterprise service bus or a message enqueue. The driver also receives notifications of the order shipment about documents uploaded by the shipper using the same medium.
      ```

As this business case warrants a real-time ingestion of crucial information of the order shipment status and document management, hence it's has been evaluated technically that a enterprise service bus or message queue is needed.

### 1. Choosing RabbitMQ

Support of RabbitMQ as light-weight option for now, is now prevalent accross the technical world, it has been evaluated and now being integrated to 3 REST APIs in this project, mainly "Order Service REST API", "Tracking Service REST API" & "Document Service REST API". Both will interact to have the order status & document status updated. Here's the RabbitMQ Docker image to spin up and begin with:

      ```docker-compose.yml
      rabbitmq:
        image: rabbitmq:management
        container_name: rabbitmq
        hostname: localhost
        ports:
          - "5672:5672"   # RabbitMQ messaging port
          - "15672:15672" # RabbitMQ Management UI port (ADD THIS)
        environment:
          - RABBITMQ_DEFAULT_USER=tms
          - RABBITMQ_DEFAULT_PASS=tms123
        volumes:
          - ./rabbitmq/queue/data:/var/lib/rabbitmq
          - ./rabbitmq/queue/log/:/var/log/rabbitmq
      ```

### 2. Integrating SignalR & Testing it

Integrating SignalR is vital as compared to the very native and powerful WebSockets, SignalR is natively developed by .NET and it has also created client side libraries for front-end application frameworks, from Angular to mobile app frameworks like Android Native Development & IOS Swift.

To create SignalR on the REST API application, a developer needs to create what is called as a "Hub Controller" and it code architecture mimics the REST APIs MVC (Model-View-Controller) principal. Here's the sample code to integrate it on the REST API application:

      ```C#
      public class TrackingHubController : Hub
      ```

Then, register this "Hub Controller" in `Program.cs` and it's done:

      ```C#
      app.MapHub<TrackingHubController>("/hubs/tracking");
      ```

To test it, here's the following code you need to test it using Postman:

    ```first-call
    URL: ws://localhost:5046/hubs/tracking
    Message: {"protocol":"json","version":1}
    ```

    ```next-call-to-send-message
    URL: ws://localhost:5046/hubs/tracking
    Message: {"type":1,"invocationId": "1","target":"ReceiveOrderShipmentUpdatesFromDriver","arguments":["3fa85f64-5717-4562-b3fc-2c963f66afa6",{"eventType":1,"description":"Driver departed warehouse","latitude":2.9317,"longitude":101.4667}]}
    ```

Run the first call and then the second call again. Ensure the port number is what you will be running, feel free to change it.

The integration had proven to be very useful, particularly when updating an order shipment's location and it's status. Since `TrackingEvent.cs` itself in Postgres database is a "hypertable" meaning this table is partitioned behind the scenes into smaller time-based chunks which speeds up inserts and enabling partition skipping during queries.

<img src="../.github/images/TMS Architecture-Document & Order Service Event-Driven Architecture.jpg" alt="TMS Architecture-Document & Order Service Event-Driven Architecture diagram" width="auto" />
<img src="../.github/images/TMS Architecture-Order & Document Service Event-Driven Architecture.jpg" alt="TMS Architecture-Order & Document Service Event-Driven Architecture diagram" width="auto" />
<img src="../.github/images/TMS Architecture-Tracking and Order Event-Driven Architecture.jpg" alt="TMS Architecture-Tracking and Order Event-Driven Architecture diagram" width="auto" />

## Data Architecture

This section explains the tables that are created and consitutes the **base of the transportation management system**. What is missing is the tables that contains the mode of transportation like trucks, vans, containers and etc. This will contain full details of the mode of transportation size, volumetric size and it's drivers. The below is the data architecture diagram:

<img src="../.github/images/TMS Architecture-Data Architecture.jpg" alt="Data Architecture diagram" width="auto" />

### 1. Client (Shipper/Receiver)

This table contains the details of the client which are represented as the shipper and receiver. The shipper can be a business customer and likewise the receiver.

### 2. Order (Shipment)

This table contains the details of an order which translates as a shipment. It creates along with the shipment goods type (not implemented), with the order number and the order status which is currently an enum value. The order status defaults to "CREATED" and it would be updated based on events of the order shipment which are delegated to event-based mechanism [See 'Event-Driven Architecture & Development](#event-driven-architecture--development).

### 3. Shipment

This table contains the order GUID as it's foreign key, indicating the order will be treated as shipment. And this table would be then used to associated with "pieces" which are the containing elements in a shipment.

### 4. Pieces

This table contains the details of the elements which are intended to be delivered in a shipment. It contains the volumetic measurements which later in the future can be used for analytics using Supervised Learning which is a technique used in machine learning.

### 5. Document

This table **only** contains document metadata for a shipment. The actual document is stored in the platform created called "SeaweedFS". And hence it contains the type of the document and the storage URL which is the path of where the document is stored in "SeaweedFS".

### 6. Tracking Event (Hypertable)

This table is the hypertable, meaning the `timescaledb` will partition this table behind the scenes for efficient real-time inserts of the shipment status while it's on the go being delivered. Meanwhile it will skip the partition when it's been queried especially with `SELECT` statements. This table will contain the event type dedicated by an enum model and the shipments longitude and latitute.

### 7. Address

This table contains the address which constitutes the origin address and the destination of the shipment. As usual it contains the street name, postcode, city, state, country and it's latitude and longitude to be used in the map to generate the map routing.

### 8. Enums

The tables below are the enums of the order status and document type:

#### a) OrderStatus

This enum table contains the statues of the order, if it's created, ready for pickup, being delivered, failed or cancelled.

#### b) DocumentType

This enum table contains the document type whether is a POD or invoice or label or others.
