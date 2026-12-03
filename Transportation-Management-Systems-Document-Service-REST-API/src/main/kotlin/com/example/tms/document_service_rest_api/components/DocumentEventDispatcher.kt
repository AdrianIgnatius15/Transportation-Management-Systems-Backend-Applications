package com.example.tms.document_service_rest_api.components

import com.example.tms.document_service_rest_api.configurations.RabbitMQConfig
import com.example.tms.document_service_rest_api.models.sealedmodels.TMSDocumentEvent
import org.springframework.amqp.rabbit.core.BatchingRabbitTemplate
import org.springframework.amqp.rabbit.core.RabbitTemplate
import org.springframework.stereotype.Component
import io.github.oshai.kotlinlogging.KotlinLogging

/**
 * ## Document Event Dispatcher
 *
 * This is a component class. This class is represented to calculate or create a specific message to be created with
 * a routing key to a specific exchange before it goes into the queue in RabbitMQ
 *
 * Exchange - The component in RabbitMQ that helps filter which message that has routing key goes into the queue
 * Routing key - It's the address of the message that categorizes where it goes and how other messages differentiates with each other
 * Object - The message itself to send to the queue
 */
@Component
class DocumentEventDispatcher(
    private val rabbitTemplate: RabbitTemplate,
    private val batchingRabbitTemplate: BatchingRabbitTemplate
) {
    companion object {
        private val TAG = DocumentEventDispatcher::class.java.name
        private val logger = KotlinLogging.logger {}
    }

    fun dispatchSingleMessageToRabbitMQ(actionSubTopic: String, dataforQueue: TMSDocumentEvent) {
        val specificRoutingKeyFor = "tms.order.$actionSubTopic"

        rabbitTemplate.convertAndSend(
            RabbitMQConfig.ORDER_EVENT_EXCHANGE_NAME,
            specificRoutingKeyFor,
            dataforQueue
        )
    }

    fun dispatchMultipleMessageToRabbitMQ(actionSubTopic: String, multipleDataForQueue: List<TMSDocumentEvent>) {
        val specificRoutingKeyFor = "tms.order.$actionSubTopic"

        multipleDataForQueue.forEach { event ->
            batchingRabbitTemplate.convertAndSend(
                RabbitMQConfig.ORDER_EVENT_EXCHANGE_NAME,
                specificRoutingKeyFor,
                event
            )
        }
    }

    fun dispatchDocumentMessageToRabbitMQ(actionSubTopic: String, dataforQueue: TMSDocumentEvent) {
        val specificRoutingKeyFor = "tms.order.documents.$actionSubTopic"

        rabbitTemplate.convertAndSend(
            RabbitMQConfig.ORDER_EVENT_EXCHANGE_NAME,
            specificRoutingKeyFor,
            dataforQueue
        )
    }
}